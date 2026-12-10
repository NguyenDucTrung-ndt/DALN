using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Tests;

[Collection("Database")]
public class ModelATmsTests
{
    private readonly TestWebApplicationFactory _factory;

    public ModelATmsTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task FleetDemoSeeder_SeedsAtLeast50DriversAnd50Vehicles_Idempotently()
    {
        await FleetDemoSeeder.SeedAsync(_factory.Services, force: true);

        int countDrivers1;
        int countVehicles1;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            countDrivers1 = await db.Drivers.CountAsync(d => d.EmployeeCode != null && d.EmployeeCode.StartsWith("TX-"));
            countVehicles1 = await db.Vehicles.CountAsync(v => !v.IsDeleted);
            var distinctVehicleTypes = await db.Vehicles.Where(v => !v.IsDeleted).Select(v => v.VehicleTypeId).Distinct().CountAsync();
            var hasSparePoolTruck = await db.Vehicles.AnyAsync(v => !v.IsDeleted && v.DriverId == null);
            var hasMaintTicket = await db.VehicleMaintenances.AnyAsync(m => m.Status == MaintenanceStatus.InProgress);

            Assert.True(countDrivers1 >= 50, $"Expected >= 50 employee drivers, got {countDrivers1}");
            Assert.True(countVehicles1 >= 50, $"Expected >= 50 company vehicles, got {countVehicles1}");
            Assert.Equal(5, distinctVehicleTypes);
            Assert.True(hasSparePoolTruck);
            Assert.True(hasMaintTicket);
        }

        // Chạy lại lần 2 phải hoàn toàn idempotent (không nhân bản)
        await FleetDemoSeeder.SeedAsync(_factory.Services, force: true);
        using (var scope2 = _factory.Services.CreateScope())
        {
            var db2 = scope2.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var countDrivers2 = await db2.Drivers.CountAsync(d => d.EmployeeCode != null && d.EmployeeCode.StartsWith("TX-"));
            var countVehicles2 = await db2.Vehicles.CountAsync(v => !v.IsDeleted);
            Assert.Equal(countDrivers1, countDrivers2);
            Assert.Equal(countVehicles1, countVehicles2);
        }
    }

    [Fact]
    public async Task PricingService_EstimatesFare_And_EstimatePriceEndpointWorks()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var pricing = scope.ServiceProvider.GetRequiredService<IPricingService>();

            var vanQuote = await pricing.EstimatePriceAsync(5, null, 1.5m, 20m);
            Assert.True(vanQuote.HasRule);
            Assert.Equal(680_000m, vanQuote.EstimatedPrice); // 400k + 20*14k

            var coldQuote = await pricing.EstimatePriceAsync(1, 4, 8m, 100m);
            Assert.True(coldQuote.HasRule);
            Assert.Equal(20m, coldQuote.SurchargePercent);
            Assert.Equal(4_800_000m, coldQuote.EstimatedPrice); // (1.2M + 2.8M) * 1.2
        }

        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "t_price");
        var resp = await shipperClient.GetAsync("/Map/EstimatePrice?vehicleTypeId=3&minPayloadTons=20&distanceKm=100");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
        Assert.True(json.GetProperty("ok").GetBoolean());
        Assert.True(json.GetProperty("hasRule").GetBoolean());
        Assert.Equal(6_700_000m, json.GetProperty("estimatedPrice").GetDecimal()); // 2.5M + 100*42k
    }

    [Fact]
    public async Task Dispatch_BlocksScheduleOverlap_And_AllowsNonOverlappingTrips()
    {
        await TestFleetHelper.RegisterShipperAsync(_factory, "t_sched");
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var (driver, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "t_sched_d", "C");

        int truckId;
        int s1Id;
        int s2OverlapId;
        int s3NonOverlapId;
        var baseTime = DateTime.UtcNow.AddDays(5);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();

            var truck = new Vehicle
            {
                DriverId = driver.Id,
                LicensePlate = $"51S{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 1,
                PayloadCapacityTons = 8m,
                HomeDepot = "TP. Hồ Chí Minh",
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(12)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Ready,
                IsAvailable = true
            };
            db.Vehicles.Add(truck);

            Shipment MakeOrder(string code, DateTime from, DateTime to) => new()
            {
                ShipmentCode = code,
                ShipperId = shipper.Id,
                CargoName = "Hàng kiểm tra lịch",
                CargoType = "FMCG",
                WeightTons = 5m,
                PickupProvince = "TP. Hồ Chí Minh",
                PickupAddress = "Q7",
                DeliveryProvince = "Đồng Nai",
                DeliveryAddress = "Biên Hòa",
                PickupTime = from,
                ExpectedDeliveryTime = to,
                OfferedPrice = 3000000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 5m }
            };

            var s1 = MakeOrder($"TL-OV1-{Guid.NewGuid().ToString("N")[..4]}", baseTime, baseTime.AddHours(8));
            var s2 = MakeOrder($"TL-OV2-{Guid.NewGuid().ToString("N")[..4]}", baseTime.AddHours(2), baseTime.AddHours(10));
            var s3 = MakeOrder($"TL-OV3-{Guid.NewGuid().ToString("N")[..4]}", baseTime.AddDays(1), baseTime.AddDays(1).AddHours(6));

            db.Shipments.AddRange(s1, s2, s3);
            await db.SaveChangesAsync();
            truckId = truck.Id;
            s1Id = s1.Id;
            s2OverlapId = s2.Id;
            s3NonOverlapId = s3.Id;

            var dispatch = scope.ServiceProvider.GetRequiredService<IDispatchService>();
            var res1 = await dispatch.AssignShipmentAsync(s1Id, truckId, driver.Id, 3000000m, dispatcherUser.Id, null);
            Assert.True(res1.Succeeded);

            // Trùng khung giờ -> phải bị từ chối
            var res2 = await dispatch.AssignShipmentAsync(s2OverlapId, truckId, driver.Id, 3000000m, dispatcherUser.Id, null);
            Assert.False(res2.Succeeded);
            Assert.Contains("trùng", res2.Message);

            // Khung giờ ngày hôm sau không chồng lấn -> cho phép điều xe
            var res3 = await dispatch.AssignShipmentAsync(s3NonOverlapId, truckId, driver.Id, 3000000m, dispatcherUser.Id, null);
            Assert.True(res3.Succeeded);
        }
    }

    [Fact]
    public async Task Maintenance_BlocksDispatch_And_CompletionRestoresReady()
    {
        await TestFleetHelper.RegisterShipperAsync(_factory, "t_maint_s");
        var adminClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var (driver, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "t_maint_d", "C");

        int vehicleId;
        int shipmentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();
            var truck = new Vehicle
            {
                DriverId = driver.Id,
                LicensePlate = $"51M{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 1,
                PayloadCapacityTons = 5m,
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(5)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Ready,
                IsAvailable = true
            };
            db.Vehicles.Add(truck);

            var ship = new Shipment
            {
                ShipmentCode = $"TL-MNT-{Guid.NewGuid().ToString("N")[..4]}",
                ShipperId = shipper.Id,
                CargoName = "Hàng test bảo trì",
                CargoType = "FMCG",
                WeightTons = 4m,
                PickupProvince = "TP. Hồ Chí Minh",
                PickupAddress = "Q1",
                DeliveryProvince = "Long An",
                DeliveryAddress = "Tân An",
                PickupTime = DateTime.UtcNow.AddDays(2),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2).AddHours(5),
                OfferedPrice = 2500000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 4m }
            };
            db.Shipments.Add(ship);
            await db.SaveChangesAsync();
            vehicleId = truck.Id;
            shipmentId = ship.Id;
        }

        // Tạo phiếu bảo dưỡng Đăng kiểm -> xe chuyển Maintenance
        var createMaint = await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Maintenance", "/Admin/Maintenance/Create", new()
        {
            ["vehicleId"] = vehicleId.ToString(),
            ["maintenanceType"] = "Đăng kiểm",
            ["description"] = "Đăng kiểm định kỳ 12 tháng",
            ["cost"] = "2500000",
            ["startDate"] = DateTime.Today.ToString("yyyy-MM-dd")
        });
        Assert.Equal(HttpStatusCode.Redirect, createMaint.StatusCode);

        int ticketId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var truck = await db.Vehicles.FirstAsync(v => v.Id == vehicleId);
            Assert.Equal(VehicleOperationalStatus.Maintenance, truck.OperationalStatus);

            var dispatch = scope.ServiceProvider.GetRequiredService<IDispatchService>();
            var blocked = await dispatch.AssignShipmentAsync(shipmentId, vehicleId, driver.Id, null, dispatcherUser.Id, null);
            Assert.False(blocked.Succeeded);
            Assert.Contains("bảo dưỡng", blocked.Message);

            ticketId = await db.VehicleMaintenances.Where(m => m.VehicleId == vehicleId).Select(m => m.Id).FirstAsync();
        }

        // Hoàn tất phiếu bảo dưỡng + gia hạn đăng kiểm -> xe trở lại Ready và điều xe thành công
        var newExpiry = DateOnly.FromDateTime(DateTime.Today.AddMonths(12));
        var completeResp = await TestAntiForgeryHelper.PostFormAsync(
            adminClient, "/Admin/Maintenance", $"/Admin/Maintenance/Complete/{ticketId}", new()
            {
                ["finalCost"] = "2800000",
                ["newInspectionExpiryDate"] = newExpiry.ToString("yyyy-MM-dd")
            });
        Assert.Equal(HttpStatusCode.Redirect, completeResp.StatusCode);

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var truckAfter = await db.Vehicles.FirstAsync(v => v.Id == vehicleId);
            Assert.Equal(VehicleOperationalStatus.Ready, truckAfter.OperationalStatus);
            Assert.Equal(newExpiry, truckAfter.InspectionExpiryDate);

            var dispatch = verifyScope.ServiceProvider.GetRequiredService<IDispatchService>();
            var assigned = await dispatch.AssignShipmentAsync(shipmentId, vehicleId, driver.Id, null, dispatcherUser.Id, null);
            Assert.True(assigned.Succeeded);
        }
    }

    [Fact]
    public async Task Finance_Expenses_AutoInvoice_Payment_MonthlyPayroll_And_WaybillAuth()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "t_fin_s");
        var unrelatedShipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "t_fin_other");
        var adminClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var (driver, driverClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "t_fin_d", "C");

        int shipmentId;
        int vehicleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.Include(s => s.User).OrderByDescending(s => s.Id).Skip(1).FirstAsync(); // shipperClient

            var truck = new Vehicle
            {
                DriverId = driver.Id,
                LicensePlate = $"51F{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 1,
                PayloadCapacityTons = 5m,
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(12)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Ready,
                IsAvailable = true
            };
            db.Vehicles.Add(truck);

            var ship = new Shipment
            {
                ShipmentCode = $"TL-FIN-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Hàng kiểm toán tài chính",
                CargoType = "FMCG",
                WeightTons = 4m,
                PickupProvince = "TP. Hồ Chí Minh",
                PickupAddress = "Cảng Cát Lái",
                DeliveryProvince = "Cần Thơ",
                DeliveryAddress = "Trà Nóc",
                EstimatedDistanceKm = 170m,
                PickupTime = DateTime.UtcNow.AddHours(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddHours(6),
                OfferedPrice = 5_000_000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 4m }
            };
            db.Shipments.Add(ship);
            await db.SaveChangesAsync();
            vehicleId = truck.Id;
            shipmentId = ship.Id;

            var dispatch = scope.ServiceProvider.GetRequiredService<IDispatchService>();
            var assignRes = await dispatch.AssignShipmentAsync(shipmentId, vehicleId, driver.Id, 5_200_000m, dispatcherUser.Id, "Ghi nhận chi phí đầy đủ");
            Assert.True(assignRes.Succeeded);
        }

        // 1. Tài xế xác nhận nhận lệnh + ghi chi phí nhiên liệu 1.000.000 đ
        var confirmResp = await TestAntiForgeryHelper.PostFormAsync(
            driverClient, "/Driver/Trips", $"/Driver/Trips/ConfirmAssignment/{shipmentId}", new());
        Assert.Equal(HttpStatusCode.Redirect, confirmResp.StatusCode);

        var expResp = await TestAntiForgeryHelper.PostFormAsync(
            driverClient, "/Driver/Trips", $"/Driver/Trips/AddExpense/{shipmentId}", new()
            {
                ["category"] = "0",
                ["amount"] = "1000000",
                ["note"] = "Đổ dầu Petrolimex"
            });
        Assert.Equal(HttpStatusCode.Redirect, expResp.StatusCode);

        // 2. Chạy vòng đời tới Completed -> tự động sinh Hóa đơn 5.200.000 đ
        foreach (var st in new[] { ShipmentStatus.GoingToPickup, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.Delivered })
        {
            await TestAntiForgeryHelper.PostFormAsync(
                driverClient, $"/Driver/Trips/Details/{shipmentId}", $"/Driver/Trips/UpdateStatus/{shipmentId}", new()
                {
                    ["targetStatus"] = ((byte)st).ToString(),
                    ["note"] = st.ToString()
                });
        }
        await TestAntiForgeryHelper.PostFormAsync(
            shipperClient, $"/Shipper/Shipments/Details/{shipmentId}", $"/Shipper/Shipments/ConfirmCompleted/{shipmentId}", new());

        int invoiceId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var inv = await db.Invoices.FirstOrDefaultAsync(i => i.ShipmentId == shipmentId);
            Assert.NotNull(inv);
            Assert.Equal(5_200_000m, inv!.Amount);
            Assert.Equal(PaymentStatus.Unpaid, inv.Status);
            invoiceId = inv.Id;
        }

        // 3. Admin ghi nhận thu tiền từng phần rồi thu đủ
        await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Finance/Invoices", $"/Admin/Finance/RecordPayment/{invoiceId}", new()
        {
            ["paymentAmount"] = "2000000",
            ["note"] = "Đặt cọc đợt 1"
        });
        await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Finance/Invoices", $"/Admin/Finance/RecordPayment/{invoiceId}", new()
        {
            ["paymentAmount"] = "3200000",
            ["note"] = "Thanh toán phần còn lại"
        });

        // 4. Tính bảng lương tháng hiện tại cho tài xế & đánh dấu đã chi trả
        var now = DateTime.UtcNow;
        var genResp = await TestAntiForgeryHelper.PostFormAsync(
            adminClient, "/Admin/Finance/Settlements", "/Admin/Finance/GenerateMonthly", new()
            {
                ["year"] = now.Year.ToString(),
                ["month"] = now.Month.ToString()
            });
        Assert.Equal(HttpStatusCode.Redirect, genResp.StatusCode);

        int settlementId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var inv = await db.Invoices.FirstAsync(i => i.Id == invoiceId);
            Assert.Equal(PaymentStatus.Paid, inv.Status);
            Assert.Equal(5_200_000m, inv.PaidAmount);

            var st = await db.DriverSettlements.FirstOrDefaultAsync(s => s.DriverId == driver.Id && s.Year == now.Year && s.Month == now.Month);
            Assert.NotNull(st);
            Assert.Equal(1, st!.CompletedTrips);
            Assert.Equal(driver.BaseSalary + driver.TripAllowanceRate, st.TotalPayable);
            settlementId = st.Id;
        }

        await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Finance/Settlements", $"/Admin/Finance/MarkSettlementPaid/{settlementId}", new());
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var st = await db.DriverSettlements.FirstAsync(s => s.Id == settlementId);
            Assert.Equal(SettlementStatus.Paid, st.Status);
        }

        // 5. Kiểm tra Phiếu Vận Đơn (Waybill) phân quyền chặt chẽ
        Assert.Equal(HttpStatusCode.OK, (await shipperClient.GetAsync($"/Shipper/Shipments/Waybill/{shipmentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await driverClient.GetAsync($"/Driver/Trips/Waybill/{shipmentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync($"/Admin/Shipments/Waybill/{shipmentId}")).StatusCode);

        var otherWaybill = await unrelatedShipperClient.GetAsync($"/Shipper/Shipments/Waybill/{shipmentId}");
        Assert.Equal(HttpStatusCode.Redirect, otherWaybill.StatusCode);
        Assert.Contains("/Account/AccessDenied", otherWaybill.Headers.Location?.ToString() ?? string.Empty);
    }
}
