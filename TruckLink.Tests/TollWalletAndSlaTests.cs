using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Helpers;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Tests;

[Collection("Database")]
public class TollWalletAndSlaTests
{
    private readonly TestWebApplicationFactory _factory;

    public TollWalletAndSlaTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static ByteArrayContent CreatePngContent()
    {
        byte[] pngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
        var c = new ByteArrayContent(pngHeader);
        c.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        return c;
    }

    private async Task<(int ShipmentId, int DriverId)> CreateAssignedTripAsync(
        ApplicationDbContext db,
        Models.Entities.Shipper shipper,
        Models.Entities.Driver driver,
        string dispatcherUserId,
        IDispatchService dispatch,
        DateTime pickupLocal,
        DateTime expectedDeliveryLocal,
        decimal fare)
    {
        var truck = new Vehicle
        {
            DriverId = driver.Id,
            LicensePlate = $"51T{Random.Shared.Next(10000, 99999)}",
            VehicleTypeId = 1,
            BodyTypeId = 1,
            PayloadCapacityTons = 5m,
            HomeDepot = "TP. Hồ Chí Minh",
            InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(12)),
            VerificationStatus = VehicleVerificationStatus.Verified,
            OperationalStatus = VehicleOperationalStatus.Ready,
            IsAvailable = true
        };
        db.Vehicles.Add(truck);

        var shipment = new Shipment
        {
            ShipmentCode = $"TL-SLA-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
            ShipperId = shipper.Id,
            CargoName = "Hàng kiểm thử Toll & SLA",
            CargoType = "FMCG",
            WeightTons = 3m,
            PickupProvince = "TP. Hồ Chí Minh",
            PickupAddress = "Cảng Cát Lái",
            DeliveryProvince = "Đồng Nai",
            DeliveryAddress = "Biên Hòa",
            EstimatedDistanceKm = 40m,
            PickupTime = pickupLocal,
            ExpectedDeliveryTime = expectedDeliveryLocal,
            OfferedPrice = fare,
            Status = ShipmentStatus.Open,
            Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 3m }
        };
        db.Shipments.Add(shipment);
        await db.SaveChangesAsync();

        var assignRes = await dispatch.AssignShipmentAsync(shipment.Id, truck.Id, driver.Id, fare, dispatcherUserId, "Lệnh test SLA");
        Assert.True(assignRes.Succeeded);
        return (shipment.Id, driver.Id);
    }

    private static async Task MoveTripToDeliveredAsync(HttpClient driverClient, int shipmentId)
    {
        foreach (var st in new[] { ShipmentStatus.GoingToPickup, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.Delivered })
        {
            var resp = await TestAntiForgeryHelper.PostFormAsync(
                driverClient, $"/Driver/Trips/Details/{shipmentId}", $"/Driver/Trips/UpdateStatus/{shipmentId}", new()
                {
                    ["targetStatus"] = ((byte)st).ToString(),
                    ["note"] = $"Step {st}"
                });
            Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        }
    }

    [Fact]
    public async Task TollReceipt_RequiresReceiptImage_DispatcherApproveCreditsWallet_BlocksDuplicate_And_PayoutWorks()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "toll_shp");
        var (dispatcherUser, dispatcherClient) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var (driver, driverClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "toll_drv", "C");

        int shipmentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();
            var dispatch = scope.ServiceProvider.GetRequiredService<IDispatchService>();
            (shipmentId, _) = await CreateAssignedTripAsync(
                db, shipper, driver, dispatcherUser.Id, dispatch,
                DateTime.Now.AddHours(-2), DateTime.Now.AddMinutes(30), 4_000_000m);
        }

        // 1. Nộp cầu đường KHÔNG có ảnh biên lai -> phải bị từ chối (không tạo record)
        var noImgResp = await TestAntiForgeryHelper.PostFormAsync(
            driverClient, $"/Driver/Trips/Index?selectedId={shipmentId}", $"/Driver/Trips/AddExpense/{shipmentId}", new()
            {
                ["category"] = ((byte)ExpenseCategory.Toll).ToString(),
                ["amount"] = "75000",
                ["note"] = "BOT thử không ảnh"
            });
        Assert.Equal(HttpStatusCode.Redirect, noImgResp.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Empty(await db.TripExpenses.Where(e => e.ShipmentId == shipmentId).ToListAsync());
        }

        // 2. Nộp 2 hóa đơn cầu đường CÓ ảnh: một cái để duyệt (85k), một cái để từ chối (50k)
        var token = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, $"/Driver/Trips/Index?selectedId={shipmentId}");
        using (var form = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent(((byte)ExpenseCategory.Toll).ToString()), "category" },
            { new StringContent("85000"), "amount" },
            { new StringContent("Vé BOT Cao tốc Long Thành"), "note" },
            { CreatePngContent(), "receiptImage", "bot-valid.png" }
        })
        {
            var resp = await driverClient.PostAsync($"/Driver/Trips/AddExpense/{shipmentId}", form);
            Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        }

        var token2 = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, $"/Driver/Trips/Index?selectedId={shipmentId}");
        using (var form2 = new MultipartFormDataContent
        {
            { new StringContent(token2), "__RequestVerificationToken" },
            { new StringContent(((byte)ExpenseCategory.Toll).ToString()), "category" },
            { new StringContent("50000"), "amount" },
            { new StringContent("Vé mờ kiểm tra từ chối"), "note" },
            { CreatePngContent(), "receiptImage", "bot-bad.png" }
        })
        {
            var resp2 = await driverClient.PostAsync($"/Driver/Trips/AddExpense/{shipmentId}", form2);
            Assert.Equal(HttpStatusCode.Redirect, resp2.StatusCode);
        }

        int approveExpenseId;
        int rejectExpenseId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var expenses = await db.TripExpenses.Where(e => e.ShipmentId == shipmentId).OrderBy(e => e.Id).ToListAsync();
            Assert.Equal(2, expenses.Count);
            Assert.All(expenses, e =>
            {
                Assert.Equal(ExpenseApprovalStatus.Pending, e.ApprovalStatus);
                Assert.False(e.WalletCredited);
                Assert.False(string.IsNullOrWhiteSpace(e.ReceiptImageUrl));
            });
            approveExpenseId = expenses[0].Id;
            rejectExpenseId = expenses[1].Id;
        }

        // 3. Điều phối viên duyệt biên lai 1 (85.000đ) -> cộng vào Ví tài xế
        var approveResp = await TestAntiForgeryHelper.PostFormAsync(
            dispatcherClient, "/Admin/Finance/TollApprovals", $"/Admin/Finance/ApproveToll/{approveExpenseId}", new());
        Assert.Equal(HttpStatusCode.Redirect, approveResp.StatusCode);

        // Thử duyệt lại lần 2 -> không được cộng trùng
        var dupApproveResp = await TestAntiForgeryHelper.PostFormAsync(
            dispatcherClient, "/Admin/Finance/TollApprovals", $"/Admin/Finance/ApproveToll/{approveExpenseId}", new());
        Assert.Equal(HttpStatusCode.Redirect, dupApproveResp.StatusCode);

        // Điều phối viên từ chối biên lai 2 (50.000đ)
        var rejectResp = await TestAntiForgeryHelper.PostFormAsync(
            dispatcherClient, "/Admin/Finance/TollApprovals", $"/Admin/Finance/RejectToll/{rejectExpenseId}", new()
            {
                ["rejectionReason"] = "Ảnh biên lai bị mờ số tiền và biển số"
            });
        Assert.Equal(HttpStatusCode.Redirect, rejectResp.StatusCode);

        // Hoàn thành chuyến -> Hóa đơn khách CHỈ thu tiền giao hàng 4.000.000đ (công ty chịu cầu đường)
        await MoveTripToDeliveredAsync(driverClient, shipmentId);
        await TestAntiForgeryHelper.PostFormAsync(
            shipperClient, $"/Shipper/Shipments/Details/{shipmentId}", $"/Shipper/Shipments/ConfirmCompleted/{shipmentId}", new());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var drv = await db.Drivers.FirstAsync(d => d.Id == driver.Id);
            Assert.Equal(85_000m, drv.WalletBalance);

            var walletTxs = await db.DriverWalletTransactions.Where(t => t.DriverId == driver.Id).ToListAsync();
            Assert.Single(walletTxs);
            Assert.Equal(WalletTransactionType.TollReimbursement, walletTxs[0].Type);
            Assert.Equal(85_000m, walletTxs[0].Amount);

            var rejectedExp = await db.TripExpenses.FirstAsync(e => e.Id == rejectExpenseId);
            Assert.Equal(ExpenseApprovalStatus.Rejected, rejectedExp.ApprovalStatus);
            Assert.False(rejectedExp.WalletCredited);

            var inv = await db.Invoices.FirstAsync(i => i.ShipmentId == shipmentId);
            Assert.Equal(4_000_000m, inv.Amount);
        }

        // Tài xế mở trang /Driver/Wallet thấy số dư 85,000 đ
        var walletPage = await driverClient.GetAsync("/Driver/Wallet");
        Assert.Equal(HttpStatusCode.OK, walletPage.StatusCode);

        // 4. Tất toán ví tài xế 85.000đ -> số dư về 0
        var payoutResp = await TestAntiForgeryHelper.PostFormAsync(
            dispatcherClient, "/Admin/Finance/TollApprovals", "/Admin/Finance/PayoutWallet", new()
            {
                ["driverId"] = driver.Id.ToString(),
                ["amount"] = "85000",
                ["note"] = "UNC #9988"
            });
        Assert.Equal(HttpStatusCode.Redirect, payoutResp.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var drv = await db.Drivers.FirstAsync(d => d.Id == driver.Id);
            Assert.Equal(0m, drv.WalletBalance);
            Assert.Equal(2, await db.DriverWalletTransactions.CountAsync(t => t.DriverId == driver.Id));
        }
    }

    [Fact]
    public async Task EarlyDelivery_AwardsPercentPerHour_ToBothDriverSalaryAndShipperInvoiceDiscount()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "early_s");
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var adminClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);
        var (driver, driverClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "early_d", "C");

        int shipmentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();
            var dispatch = scope.ServiceProvider.GetRequiredService<IDispatchService>();
            // Giao sớm ~3 giờ 15 phút -> earlyHours = 3 -> thưởng 3% của 10.000.000 = 300.000đ
            (shipmentId, _) = await CreateAssignedTripAsync(
                db, shipper, driver, dispatcherUser.Id, dispatch,
                DateTime.Now.AddHours(-5), DateTime.Now.AddHours(3).AddMinutes(15), 10_000_000m);
        }

        await MoveTripToDeliveredAsync(driverClient, shipmentId);
        await TestAntiForgeryHelper.PostFormAsync(
            shipperClient, $"/Shipper/Shipments/Details/{shipmentId}", $"/Shipper/Shipments/ConfirmCompleted/{shipmentId}", new());

        var now = DateTime.UtcNow;
        await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Finance/Settlements", "/Admin/Finance/GenerateMonthly", new()
        {
            ["year"] = now.Year.ToString(),
            ["month"] = now.Month.ToString()
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var ship = await db.Shipments.Include(s => s.Invoice).FirstAsync(s => s.Id == shipmentId);

            Assert.Equal(DeliverySlaStatus.Early, ship.SlaStatus);
            Assert.Equal(3, ship.EarlyHours);
            Assert.Equal(3.00m, ship.EarlyBonusPercent);
            Assert.Equal(300_000m, ship.EarlyDeliveryBonus);
            Assert.Equal(300_000m, ship.EarlyInvoiceDiscount);

            Assert.NotNull(ship.Invoice);
            Assert.Equal(10_000_000m, ship.Invoice!.BaseFreightAmount);
            Assert.Equal(300_000m, ship.Invoice.EarlyDiscountAmount);
            Assert.Equal(9_700_000m, ship.Invoice.Amount);

            var st = await db.DriverSettlements.FirstAsync(x => x.DriverId == driver.Id && x.Year == now.Year && x.Month == now.Month);
            Assert.Equal(300_000m, st.Bonus);
            Assert.Equal(0m, st.Deduction);
            Assert.Equal(driver.BaseSalary + driver.TripAllowanceRate + 300_000m, st.TotalPayable);
        }
    }

    [Fact]
    public async Task LateDelivery_Under3hEntersReview_Over3hDeducts30kPerHour_And_WaiveWithReasonClearsDeduction()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "late_s");
        var (dispatcherUser, dispatcherClient) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var adminClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);
        var (driverReview, driverReviewClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "late_rev", "C");
        var (driverPen, driverPenClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "late_pen", "C");

        int reviewShipId;
        int penalizedShipId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();
            var dispatch = scope.ServiceProvider.GetRequiredService<IDispatchService>();

            // Chuyến 1: trễ 2 giờ (≤ 3h) -> Vào diện xem xét (LateUnderReview, phạt = 0)
            (reviewShipId, _) = await CreateAssignedTripAsync(
                db, shipper, driverReview, dispatcherUser.Id, dispatch,
                DateTime.Now.AddHours(-8), DateTime.Now.AddHours(-2), 5_000_000m);

            // Chuyến 2: trễ 4 giờ 15 phút (> 3h) -> Phạt tự động ceil(4.25)*30k = 5 * 30.000 = 150.000đ
            (penalizedShipId, _) = await CreateAssignedTripAsync(
                db, shipper, driverPen, dispatcherUser.Id, dispatch,
                DateTime.Now.AddHours(-10), DateTime.Now.AddHours(-4).AddMinutes(-15), 5_000_000m);
        }

        await MoveTripToDeliveredAsync(driverReviewClient, reviewShipId);
        await MoveTripToDeliveredAsync(driverPenClient, penalizedShipId);

        await TestAntiForgeryHelper.PostFormAsync(shipperClient, $"/Shipper/Shipments/Details/{reviewShipId}", $"/Shipper/Shipments/ConfirmCompleted/{reviewShipId}", new());
        await TestAntiForgeryHelper.PostFormAsync(shipperClient, $"/Shipper/Shipments/Details/{penalizedShipId}", $"/Shipper/Shipments/ConfirmCompleted/{penalizedShipId}", new());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var sRev = await db.Shipments.FirstAsync(s => s.Id == reviewShipId);
            var sPen = await db.Shipments.FirstAsync(s => s.Id == penalizedShipId);

            Assert.Equal(DeliverySlaStatus.LateUnderReview, sRev.SlaStatus);
            Assert.Equal(0m, sRev.LateDeliveryPenalty);

            Assert.Equal(DeliverySlaStatus.LatePenalized, sPen.SlaStatus);
            Assert.Equal(5, sPen.LateHours);
            Assert.Equal(150_000m, sPen.LateDeliveryPenalty);
        }

        // Trước khi miễn phạt: tính lương thì driverPen bị trừ 150.000đ
        var now = DateTime.UtcNow;
        await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Finance/Settlements", "/Admin/Finance/GenerateMonthly", new()
        {
            ["year"] = now.Year.ToString(),
            ["month"] = now.Month.ToString()
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stPen = await db.DriverSettlements.FirstAsync(s => s.DriverId == driverPen.Id && s.Year == now.Year && s.Month == now.Month);
            Assert.Equal(150_000m, stPen.Deduction);
        }

        // Điều phối viên: (1) Miễn trừ phạt cho chuyến >3h với lý do Bão lũ; (2) Miễn trừ phạt cho chuyến ≤3h với lý do Kẹt xe
        var waiveResp = await TestAntiForgeryHelper.PostFormAsync(
            dispatcherClient, "/Admin/Finance/SlaReviews", "/Admin/Finance/WaivePenalty", new()
            {
                ["shipmentId"] = penalizedShipId.ToString(),
                ["category"] = ((byte)PenaltyWaiveReasonCategory.WeatherDisaster).ToString(),
                ["reason"] = "Bão số 5 gây ngập sâu tuyến QL1A, xe phải dừng chờ nước rút."
            });
        Assert.Equal(HttpStatusCode.Redirect, waiveResp.StatusCode);

        await TestAntiForgeryHelper.PostFormAsync(
            dispatcherClient, "/Admin/Finance/SlaReviews", "/Admin/Finance/WaivePenalty", new()
            {
                ["shipmentId"] = reviewShipId.ToString(),
                ["category"] = ((byte)PenaltyWaiveReasonCategory.TrafficJam).ToString(),
                ["reason"] = "Kẹt xe 2 giờ do tai nạn tại nút giao An Phú."
            });

        // Tái tổng hợp bảng lương -> Deduction trở về 0
        await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Finance/Settlements", "/Admin/Finance/GenerateMonthly", new()
        {
            ["year"] = now.Year.ToString(),
            ["month"] = now.Month.ToString()
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var sPenAfter = await db.Shipments.FirstAsync(s => s.Id == penalizedShipId);
            Assert.Equal(DeliverySlaStatus.LateWaived, sPenAfter.SlaStatus);
            Assert.True(sPenAfter.PenaltyWaived);
            Assert.Equal(PenaltyWaiveReasonCategory.WeatherDisaster, sPenAfter.PenaltyWaiveCategory);
            Assert.Equal(0m, sPenAfter.LateDeliveryPenalty);

            var stPenAfter = await db.DriverSettlements.FirstAsync(s => s.DriverId == driverPen.Id && s.Year == now.Year && s.Month == now.Month);
            Assert.Equal(0m, stPenAfter.Deduction);
            Assert.Equal(driverPen.BaseSalary + driverPen.TripAllowanceRate, stPenAfter.TotalPayable);
        }
    }

    [Fact]
    public void DeliverySlaHelper_EvaluatesBoundaryConditionsCorrectly()
    {
        var baseLocal = new DateTime(2026, 12, 12, 16, 0, 0, DateTimeKind.Local);

        // Sớm đúng 1h -> 1%
        var early1h = DeliverySlaHelper.Evaluate(baseLocal, baseLocal.AddHours(-1).ToUniversalTime(), 2_000_000m);
        Assert.Equal(DeliverySlaStatus.Early, early1h.SlaStatus);
        Assert.Equal(1, early1h.EarlyHours);
        Assert.Equal(20_000m, early1h.EarlyDeliveryBonus);

        // Sớm 45 phút (< 1h) -> OnTime, không thưởng
        var onTime = DeliverySlaHelper.Evaluate(baseLocal, baseLocal.AddMinutes(-45).ToUniversalTime(), 2_000_000m);
        Assert.Equal(DeliverySlaStatus.OnTime, onTime.SlaStatus);
        Assert.Equal(0m, onTime.EarlyDeliveryBonus);

        // Trễ đúng 3h00p -> vẫn nằm trong diện xem xét (<= 3h)
        var late3h = DeliverySlaHelper.Evaluate(baseLocal, baseLocal.AddHours(3).ToUniversalTime(), 2_000_000m);
        Assert.Equal(DeliverySlaStatus.LateUnderReview, late3h.SlaStatus);
        Assert.Equal(0m, late3h.LateDeliveryPenalty);

        // Trễ 3h01p -> phạt 4h * 30k = 120k
        var lateOver3h = DeliverySlaHelper.Evaluate(baseLocal, baseLocal.AddHours(3).AddMinutes(1).ToUniversalTime(), 2_000_000m);
        Assert.Equal(DeliverySlaStatus.LatePenalized, lateOver3h.SlaStatus);
        Assert.Equal(4, lateOver3h.LateHours);
        Assert.Equal(120_000m, lateOver3h.LateDeliveryPenalty);
    }
}
