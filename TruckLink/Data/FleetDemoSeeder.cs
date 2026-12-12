using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Data;

/// <summary>
/// Khởi tạo dữ liệu đội xe công ty chuẩn (Model A):
/// - 1 Điều phối viên (Dispatcher) + 1 Khách hàng mẫu (Shipper)
/// - 50 tài xế nhân viên công ty (TX-001..TX-050)
/// - 50 xe tải &amp; container các loại phân bổ tại 6 kho bãi
/// - Phiếu bảo dưỡng, cảnh báo hết hạn và chuyến hàng vận hành mẫu (chỉ seed khi hệ thống chưa có dữ liệu)
/// </summary>
public static class FleetDemoSeeder
{
    public static readonly string[] CompanyDepots =
    {
        "TP. Hồ Chí Minh",
        "Bình Dương",
        "Hà Nội",
        "Hải Phòng",
        "Đà Nẵng",
        "Cần Thơ"
    };

    private static readonly string[] Ho = { "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Vũ", "Võ", "Đặng", "Bùi", "Đỗ" };
    private static readonly string[] Dem = { "Văn", "Minh", "Hoàng", "Quốc", "Thanh", "Đức", "Hữu", "Anh", "Tuấn", "Quang" };
    private static readonly string[] Ten = { "Hùng", "Dũng", "Nam", "Bình", "Tài", "Phúc", "Lộc", "Thắng", "Cường", "Long", "Khánh", "Phong", "Kiên", "Tuấn" };

    public static async Task SeedAsync(IServiceProvider services, bool force = false)
    {
        using var scope = services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        if (!force && !configuration.GetValue<bool>("FleetDemoSeed:Enabled"))
        {
            return;
        }

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("FleetDemoSeeder");

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        // 1. Điều phối viên mặc định
        await EnsureStaffUserAsync(
            userManager,
            "dispatcher@trucklink.vn",
            "Dispatch@2026!",
            "Nguyễn Hoàng Điều Phối",
            "0900112233",
            "Kho Trung Tâm Tân Tạo, Bình Tân, TP. Hồ Chí Minh",
            AppRoles.Dispatcher,
            logger);

        // 2. Khách hàng doanh nghiệp mẫu
        var shipperUser = await EnsureStaffUserAsync(
            userManager,
            "khachhang@trucklink.vn",
            "Shipper@2026!",
            "Công ty CP Phân Phối Minh An",
            "0908889900",
            "Lô B4 KCN Sóng Thần 2, Dĩ An, Bình Dương",
            AppRoles.Shipper,
            logger);

        var shipper = await db.Shippers.FirstOrDefaultAsync(s => s.UserId == shipperUser.Id);
        if (shipper == null)
        {
            shipper = new Models.Entities.Shipper
            {
                UserId = shipperUser.Id,
                CompanyName = "Công ty CP Phân Phối Minh An",
                ShipperType = ShipperType.Business,
                TaxCode = "0312456789",
                BusinessAddress = "Lô B4 KCN Sóng Thần 2, Dĩ An, Bình Dương",
                ContactPhone = "0908889900",
                VerificationStatus = AccountVerificationStatus.Verified,
                VerifiedAt = now.AddMonths(-6),
                CreatedAt = now.AddMonths(-6)
            };
            db.Shippers.Add(shipper);
            await db.SaveChangesAsync();
        }

        // 3. Khởi tạo 50 tài xế nhân viên công ty (TX-001..TX-050)
        // 10 tài xế B2 (xe <= 3.5T), 25 tài xế C (xe 5T - 15T), 15 tài xế FC (đầu kéo / container)
        var driversByCode = await db.Drivers
            .Where(d => d.EmployeeCode != null)
            .ToDictionaryAsync(d => d.EmployeeCode!, StringComparer.OrdinalIgnoreCase);

        for (var i = 1; i <= 50; i++)
        {
            var code = $"TX-{i:D3}";
            var email = $"tx{i:D3}@trucklink.vn";
            var depot = CompanyDepots[(i - 1) % CompanyDepots.Length];
            var licenseClass = i <= 10 ? "B2" : (i <= 35 ? "C" : "FC");
            var fullName = $"{Ho[(i * 3) % Ho.Length]} {Dem[(i * 5) % Dem.Length]} {Ten[(i * 7) % Ten.Length]}";

            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = fullName,
                    PhoneNumber = $"0901{i:D6}",
                    Address = $"Bãi xe {depot}",
                    IsActive = true,
                    CreatedAt = now.AddDays(-180 + i)
                };
                var createResult = await userManager.CreateAsync(user, "Driver@2026!");
                if (!createResult.Succeeded)
                {
                    logger.LogWarning("Không thể tạo tài xế mẫu {Email}: {Errors}",
                        email, string.Join("; ", createResult.Errors.Select(e => e.Description)));
                    continue;
                }
            }

            if (!await userManager.IsInRoleAsync(user, AppRoles.Driver))
            {
                await userManager.AddToRoleAsync(user, AppRoles.Driver);
            }

            if (!driversByCode.ContainsKey(code))
            {
                // 4 tài xế có GPLX sắp hết hạn trong 10..25 ngày để hiển thị cảnh báo
                var expiryDate = i is 4 or 16 or 28 or 42
                    ? today.AddDays(8 + (i % 15))
                    : today.AddDays(240 + i * 18);

                var availability = i >= 49
                    ? DriverAvailabilityStatus.OnLeave
                    : DriverAvailabilityStatus.Available;

                var driver = new Models.Entities.Driver
                {
                    UserId = user.Id,
                    EmployeeCode = code,
                    IdentityNumber = $"07909{i:D7}",
                    LicenseNumber = $"GPLX-{licenseClass}-{i:D4}",
                    LicenseClass = licenseClass,
                    LicenseExpiryDate = expiryDate,
                    YearsOfExperience = 2 + (i % 12),
                    BaseDepot = depot,
                    HireDate = today.AddMonths(-(6 + i % 36)),
                    BaseSalary = licenseClass == "FC" ? 13_500_000m : (licenseClass == "C" ? 10_500_000m : 9_000_000m),
                    TripAllowanceRate = licenseClass == "FC" ? 550_000m : (licenseClass == "C" ? 400_000m : 300_000m),
                    AvailabilityStatus = availability,
                    VerificationStatus = AccountVerificationStatus.Verified,
                    VerifiedAt = now.AddDays(-90),
                    AverageRating = Math.Round(4.6m + (i % 4) * 0.1m, 2),
                    CompletedTripsCount = 10 + (i % 35),
                    CreatedAt = now.AddDays(-180 + i)
                };
                db.Drivers.Add(driver);
                driversByCode[code] = driver;
            }
        }
        await db.SaveChangesAsync();

        // Nạp lại danh sách Driver đã có Id thực từ DB
        var allSeedDrivers = await db.Drivers
            .Where(d => d.EmployeeCode != null && d.EmployeeCode.StartsWith("TX-"))
            .OrderBy(d => d.EmployeeCode)
            .ToListAsync();

        // 4. Khởi tạo 50 xe tải & container các loại thuộc đội xe công ty
        var platePrefixes = new[] { "51C", "61C", "29C", "15C", "43C", "65C" };
        var brands = new[] { "Hino", "Isuzu", "Hyundai", "Thaco Foton", "Howo", "Chenglong", "Dongfeng" };

        var specs = Build50TruckSpecs();
        var existingPlates = new HashSet<string>(
            await db.Vehicles.Where(v => !v.IsDeleted).Select(v => v.LicensePlate).ToListAsync(),
            StringComparer.OrdinalIgnoreCase);

        var createdVehicles = new List<Vehicle>();
        for (var idx = 0; idx < specs.Count; idx++)
        {
            var spec = specs[idx];
            var seq = idx + 1;
            var depotIdx = idx % CompanyDepots.Length;
            var plate = $"{platePrefixes[depotIdx]}-{100 + seq:D3}.{(10 + seq) % 90 + 10:D2}";
            if (existingPlates.Contains(plate))
            {
                continue;
            }

            // 45 xe gán tài xế cố định phù hợp hạng GPLX, 5 xe cuối (46..50) để DriverId = null (xe dự phòng)
            int? assignedDriverId = null;
            if (idx < 45)
            {
                var matchingDriver = FindDefaultDriverForSpec(allSeedDrivers, idx, spec);
                assignedDriverId = matchingDriver?.Id;
            }

            // 3 xe (idx 12, 27, 41) đang ở trạng thái Bảo trì; 4 xe (idx 5, 18, 31, 44) sắp hết đăng kiểm
            var isMaintenance = idx is 12 or 27 or 41;
            var inspectionExpiry = idx is 5 or 18 or 31 or 44
                ? today.AddDays(7 + (idx % 18))
                : today.AddDays(160 + idx * 5);

            var vehicle = new Vehicle
            {
                DriverId = assignedDriverId,
                LicensePlate = plate,
                VehicleTypeId = spec.VehicleTypeId,
                BodyTypeId = spec.BodyTypeId,
                LoadCapacityId = spec.LoadCapacityId,
                PayloadCapacityTons = spec.PayloadTons,
                ContainerSizeFeet = spec.ContainerFeet,
                LengthMeters = spec.LengthM,
                WidthMeters = spec.WidthM,
                HeightMeters = spec.HeightM,
                CargoVolumeM3 = Math.Round(spec.LengthM * spec.WidthM * spec.HeightM, 2),
                Brand = brands[idx % brands.Length],
                ManufactureYear = 2019 + (idx % 7),
                HomeDepot = CompanyDepots[depotIdx],
                CurrentOdometerKm = 32_000 + seq * 4_850,
                InspectionExpiryDate = inspectionExpiry,
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = isMaintenance ? VehicleOperationalStatus.Maintenance : VehicleOperationalStatus.Ready,
                IsAvailable = !isMaintenance,
                IsDeleted = false,
                VerifiedAt = now.AddDays(-60),
                CreatedAt = now.AddDays(-120 + idx)
            };

            db.Vehicles.Add(vehicle);
            createdVehicles.Add(vehicle);
            existingPlates.Add(plate);
        }
        await db.SaveChangesAsync();

        // Tạo phiếu bảo dưỡng cho các xe đang ở trạng thái Maintenance nếu chưa có
        var maintenanceVehicles = await db.Vehicles
            .Where(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.Maintenance)
            .ToListAsync();

        foreach (var mv in maintenanceVehicles)
        {
            var hasOpenTicket = await db.VehicleMaintenances
                .AnyAsync(m => m.VehicleId == mv.Id && m.Status != MaintenanceStatus.Completed);
            if (!hasOpenTicket)
            {
                db.VehicleMaintenances.Add(new VehicleMaintenance
                {
                    VehicleId = mv.Id,
                    MaintenanceType = mv.Id % 2 == 0 ? "Bảo dưỡng định kỳ 50.000 km" : "Kiểm tra phanh & lốp",
                    Description = $"Bảo dưỡng xưởng cho xe {mv.LicensePlate} tại trạm {mv.HomeDepot ?? "TP. Hồ Chí Minh"}.",
                    Cost = mv.PayloadCapacityTons >= 10 ? 6_500_000m : 3_200_000m,
                    StartDate = now.AddDays(-2),
                    NextServiceDate = today.AddMonths(3),
                    OdometerKm = mv.CurrentOdometerKm,
                    Status = MaintenanceStatus.InProgress,
                    CreatedAt = now.AddDays(-2)
                });
            }
        }
        await db.SaveChangesAsync();

        // 5. Seed đơn hàng, chi phí & hóa đơn mẫu cho Khách hàng & TX-001 nếu khách hàng mẫu chưa có chuyến nào
        var shipperHasShipments = await db.Shipments.AnyAsync(s => s.ShipperId == shipper.Id);
        if (!shipperHasShipments)
        {
            await SeedSampleShipmentsAsync(db, shipper, allSeedDrivers, now);
        }
    }

    private static async Task SeedSampleShipmentsAsync(
        ApplicationDbContext db,
        Models.Entities.Shipper shipper,
        List<Models.Entities.Driver> drivers,
        DateTime now)
    {
        var readyVehicles = await db.Vehicles
            .Include(v => v.VehicleType)
            .Where(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Verified && v.OperationalStatus == VehicleOperationalStatus.Ready)
            .ToListAsync();

        if (readyVehicles.Count < 4 || drivers.Count < 4)
        {
            return;
        }

        // Chuyến 1: Open chờ điều phối (HCM -> Bình Dương)
        var sOpen1 = new Shipment
        {
            ShipmentCode = $"TL-{now:yyyyMMdd}-TMS01",
            ShipperId = shipper.Id,
            CargoName = "Linh kiện cơ khí & máy nén công nghiệp",
            CargoType = "Máy móc thiết bị",
            Quantity = 12,
            QuantityUnit = "pallet",
            WeightTons = 6.5m,
            VolumeM3 = 22m,
            PickupProvince = "TP. Hồ Chí Minh",
            PickupAddress = "Cảng Cát Lái, TP. Thủ Đức, TP. Hồ Chí Minh",
            PickupLatitude = 10.7615m,
            PickupLongitude = 106.7915m,
            DeliveryProvince = "Bình Dương",
            DeliveryAddress = "KCN VSIP 1, Thuận An, Bình Dương",
            DeliveryLatitude = 10.9277m,
            DeliveryLongitude = 106.7230m,
            EstimatedDistanceKm = 28.4m,
            EstimatedDurationMinutes = 52,
            PickupTime = now.AddHours(6),
            ExpectedDeliveryTime = now.AddHours(10),
            OfferedPrice = 2_100_000m,
            QuotedPrice = 1_850_000m,
            Notes = "Ưu tiên xe thùng kín hoặc mui bạt 8 tấn có bạt che kỹ.",
            Status = ShipmentStatus.Open,
            CreatedAt = now.AddHours(-2),
            Requirement = new ShipmentRequirement
            {
                RequiredVehicleTypeId = 1,
                MinPayloadTons = 5m,
                SpecialRequirements = "Giao trong khung giờ hành chính"
            }
        };
        sOpen1.StatusHistories.Add(new ShipmentStatusHistory
        {
            ChangedByUserId = shipper.UserId,
            NewStatus = ShipmentStatus.Open,
            Note = "Khách hàng gửi đơn mới chờ Điều phối viên phân xe.",
            ChangedAt = now.AddHours(-2)
        });

        // Chuyến 2: Open chờ điều phối Container 40ft (Hải Phòng -> Hà Nội)
        var sOpen2 = new Shipment
        {
            ShipmentCode = $"TL-{now:yyyyMMdd}-TMS02",
            ShipperId = shipper.Id,
            CargoName = "Container hạt nhựa nguyên sinh xuất khẩu",
            CargoType = "Hóa chất - Nhựa công nghiệp",
            Quantity = 1,
            QuantityUnit = "cont 40ft",
            WeightTons = 24m,
            VolumeM3 = 64m,
            PickupProvince = "Hải Phòng",
            PickupAddress = "Cảng Tân Vũ, Hải An, Hải Phòng",
            PickupLatitude = 20.8407m,
            PickupLongitude = 106.7834m,
            DeliveryProvince = "Hà Nội",
            DeliveryAddress = "KCN Bắc Thăng Long, Đông Anh, Hà Nội",
            DeliveryLatitude = 21.1192m,
            DeliveryLongitude = 105.7812m,
            EstimatedDistanceKm = 124.5m,
            EstimatedDurationMinutes = 135,
            PickupTime = now.AddHours(10),
            ExpectedDeliveryTime = now.AddHours(18),
            OfferedPrice = 7_900_000m,
            QuotedPrice = 7_730_000m,
            Notes = "Yêu cầu tài xế có bằng FC và xe đầu kéo/container 40 feet.",
            Status = ShipmentStatus.Open,
            CreatedAt = now.AddHours(-1),
            Requirement = new ShipmentRequirement
            {
                RequiredVehicleTypeId = 3,
                MinPayloadTons = 20m,
                RequiredContainerSizeFeet = 40,
                SpecialRequirements = "Kẹp chì hải quan tại cảng"
            }
        };
        sOpen2.StatusHistories.Add(new ShipmentStatusHistory
        {
            ChangedByUserId = shipper.UserId,
            NewStatus = ShipmentStatus.Open,
            Note = "Khách hàng gửi đơn Container 40ft chờ Điều phối viên phân xe.",
            ChangedAt = now.AddHours(-1)
        });

        // Chuyến 3: InTransit giao cho TX-001 chạy xe Van/nhẹ của TX-001 (TP.HCM -> Đồng Nai)
        var tx001 = drivers.FirstOrDefault(d => d.EmployeeCode == "TX-001") ?? drivers.First(d => d.LicenseClass is "B2" or "C" or "FC");
        var truckTx001 = readyVehicles.FirstOrDefault(v => v.DriverId == tx001.Id) ?? readyVehicles[0];
        var sTransit = new Shipment
        {
            ShipmentCode = $"TL-{now:yyyyMMdd}-TMS03",
            ShipperId = shipper.Id,
            AssignedDriverId = tx001.Id,
            AssignedVehicleId = truckTx001.Id,
            CargoName = "Hàng tiêu dùng & Nước giải khát đóng thùng",
            CargoType = "Hàng tiêu dùng",
            Quantity = 80,
            QuantityUnit = "thùng",
            WeightTons = 1.0m,
            VolumeM3 = 6m,
            PickupProvince = "TP. Hồ Chí Minh",
            PickupAddress = "KCN Tân Tạo, Bình Tân, TP. Hồ Chí Minh",
            PickupLatitude = 10.7429m,
            PickupLongitude = 106.5924m,
            DeliveryProvince = "Đồng Nai",
            DeliveryAddress = "KCN Amata, Biên Hòa, Đồng Nai",
            DeliveryLatitude = 10.9574m,
            DeliveryLongitude = 106.8768m,
            EstimatedDistanceKm = 42.5m,
            EstimatedDurationMinutes = 68,
            PickupTime = now.AddHours(-3),
            ExpectedDeliveryTime = now.AddHours(3),
            OfferedPrice = 1_200_000m,
            QuotedPrice = 1_000_000m,
            FinalPrice = 1_200_000m,
            Status = ShipmentStatus.InTransit,
            AssignedAt = now.AddHours(-5),
            CreatedAt = now.AddDays(-1),
            Requirement = new ShipmentRequirement { RequiredVehicleTypeId = truckTx001.VehicleTypeId, MinPayloadTons = 1m }
        };
        truckTx001.OperationalStatus = VehicleOperationalStatus.OnTrip;
        tx001.AvailabilityStatus = DriverAvailabilityStatus.OnTrip;

        // Chuyến 4: Completed giao cho TX-001 kèm chi phí và hóa đơn (TP.HCM -> Bình Dương)
        var truckHeavy = readyVehicles.FirstOrDefault(v => v.Id != truckTx001.Id && v.VehicleTypeId == 1 && v.PayloadCapacityTons >= 10) ?? readyVehicles[1];
        var driverHeavy = tx001;
        var sDone = new Shipment
        {
            ShipmentCode = $"TL-{now.AddDays(-3):yyyyMMdd}-TMS04",
            ShipperId = shipper.Id,
            AssignedDriverId = driverHeavy.Id,
            AssignedVehicleId = truckTx001.Id,
            CargoName = "Thiết bị y tế & vật tư phòng sạch",
            CargoType = "Dược phẩm - Y tế",
            Quantity = 18,
            QuantityUnit = "kiện",
            WeightTons = 0.9m,
            VolumeM3 = 5m,
            PickupProvince = "TP. Hồ Chí Minh",
            PickupAddress = "Quận 7, TP. Hồ Chí Minh",
            PickupLatitude = 10.7340m,
            PickupLongitude = 106.7218m,
            DeliveryProvince = "Bình Dương",
            DeliveryAddress = "KCN VSIP 2, Thủ Dầu Một, Bình Dương",
            DeliveryLatitude = 11.0537m,
            DeliveryLongitude = 106.6812m,
            EstimatedDistanceKm = 54.0m,
            EstimatedDurationMinutes = 85,
            PickupTime = now.AddDays(-3),
            ExpectedDeliveryTime = now.AddDays(-2),
            OfferedPrice = 1_450_000m,
            QuotedPrice = 1_160_000m,
            FinalPrice = 1_450_000m,
            PaymentStatus = PaymentStatus.Paid,
            Status = ShipmentStatus.Completed,
            AssignedAt = now.AddDays(-3).AddHours(-4),
            CompletedAt = now.AddDays(-2).AddHours(1),
            CreatedAt = now.AddDays(-4),
            Requirement = new ShipmentRequirement { RequiredVehicleTypeId = truckTx001.VehicleTypeId, MinPayloadTons = 1m }
        };

        db.Shipments.AddRange(sOpen1, sOpen2, sTransit, sDone);
        await db.SaveChangesAsync();

        db.Bookings.AddRange(
            new Booking
            {
                ShipmentId = sTransit.Id,
                DriverId = tx001.Id,
                VehicleId = truckTx001.Id,
                AcceptedPrice = 1_200_000m,
                Status = BookingStatus.Active,
                BookedAt = now.AddHours(-5),
                DriverConfirmedAt = now.AddHours(-4),
                DispatchNote = "Xuất bến đúng giờ, kiểm tra niêm phong."
            },
            new Booking
            {
                ShipmentId = sDone.Id,
                DriverId = driverHeavy.Id,
                VehicleId = truckTx001.Id,
                AcceptedPrice = 1_450_000m,
                Status = BookingStatus.Completed,
                BookedAt = now.AddDays(-3).AddHours(-4),
                DriverConfirmedAt = now.AddDays(-3).AddHours(-3),
                CompletedAt = now.AddDays(-2).AddHours(1),
                DispatchNote = "Giao nhận hoàn tất tại kho VSIP 2."
            });

        db.TripExpenses.AddRange(
            new TripExpense
            {
                ShipmentId = sTransit.Id,
                Category = ExpenseCategory.Fuel,
                Amount = 450_000m,
                Note = "Đổ dầu Diesel tại trạm Petrolimex Bình Chánh",
                RecordedByUserId = tx001.UserId,
                ExpenseDate = now.AddHours(-2)
            },
            new TripExpense
            {
                ShipmentId = sDone.Id,
                Category = ExpenseCategory.Fuel,
                Amount = 380_000m,
                Note = "Nhiên liệu tuyến TP.HCM - Bình Dương",
                RecordedByUserId = driverHeavy.UserId,
                ExpenseDate = now.AddDays(-2)
            },
            new TripExpense
            {
                ShipmentId = sDone.Id,
                Category = ExpenseCategory.Toll,
                Amount = 75_000m,
                Note = "Phí trạm BOT Xa lộ Hà Nội",
                RecordedByUserId = driverHeavy.UserId,
                ExpenseDate = now.AddDays(-2)
            });

        db.Invoices.Add(new Invoice
        {
            InvoiceNumber = $"INV-{now:yyyyMM}-{sDone.Id:D4}",
            ShipmentId = sDone.Id,
            ShipperId = shipper.Id,
            BaseFreightAmount = 1_450_000m,
            EarlyDiscountAmount = 0m,
            Amount = 1_450_000m,
            PaidAmount = 1_450_000m,
            Status = PaymentStatus.Paid,
            IssuedAt = now.AddDays(-2),
            DueDate = now.AddDays(13),
            PaidAt = now.AddDays(-1),
            Note = "Khách hàng thanh toán chuyển khoản đầy đủ."
        });

        await db.SaveChangesAsync();
    }

    private static Models.Entities.Driver? FindDefaultDriverForSpec(
        List<Models.Entities.Driver> drivers,
        int idx,
        TruckSpec spec)
    {
        var needsFc = spec.VehicleTypeId is 2 or 3 || spec.ContainerFeet.HasValue;
        var needsC = spec.PayloadTons >= 3.5m;

        var preferred = drivers.Where(d =>
            d.AvailabilityStatus == DriverAvailabilityStatus.Available &&
            (needsFc
                ? d.LicenseClass == "FC"
                : needsC
                    ? d.LicenseClass is "C" or "FC"
                    : d.LicenseClass is "B2" or "C" or "FC")).ToList();

        return preferred.Count == 0 ? null : preferred[idx % preferred.Count];
    }

    private static List<TruckSpec> Build50TruckSpecs()
    {
        var list = new List<TruckSpec>(50);
        // 6 Van 1.5T (VehicleTypeId 5)
        for (var i = 0; i < 6; i++)
            list.Add(new TruckSpec(5, i % 3 == 0 ? 4 : 2, i % 2 == 0 ? 1 : 2, i % 2 == 0 ? 1.0m : 1.5m, null, 3.2m, 1.7m, 1.7m));
        // 10 Xe tải nhẹ 2T - 3.5T (VehicleTypeId 1)
        for (var i = 0; i < 10; i++)
            list.Add(new TruckSpec(1, (i % 3) switch { 0 => 1, 1 => 2, _ => 4 }, i < 5 ? 2 : 3, i < 5 ? 2.0m : 3.5m, null, 4.3m, 1.9m, 1.9m));
        // 12 Xe tải trung 5T - 8T (VehicleTypeId 1)
        for (var i = 0; i < 12; i++)
            list.Add(new TruckSpec(1, (i % 4) + 1, i < 6 ? 4 : 5, i < 6 ? 5.0m : 8.0m, null, 6.2m, 2.2m, 2.2m));
        // 8 Xe tải nặng 10T - 15T (VehicleTypeId 1)
        for (var i = 0; i < 8; i++)
            list.Add(new TruckSpec(1, i % 2 == 0 ? 1 : (i % 4 == 1 ? 2 : 3), i < 4 ? 6 : 7, i < 4 ? 10.0m : 15.0m, null, 9.4m, 2.35m, 2.5m));
        // 4 Xe ben 8T - 15T (VehicleTypeId 4, BodyTypeId 6)
        for (var i = 0; i < 4; i++)
            list.Add(new TruckSpec(4, 6, i < 2 ? 5 : 7, i < 2 ? 8.0m : 15.0m, null, 5.2m, 2.3m, 1.6m));
        // 4 Xe đầu kéo (VehicleTypeId 2, Container 40ft / Rơ-moóc sàn)
        for (var i = 0; i < 4; i++)
            list.Add(new TruckSpec(2, i % 2 == 0 ? 8 : 5, 9, 30.0m, 40, 12.2m, 2.4m, 2.6m));
        // 6 Xe Container (3x 20ft + 3x 40ft, VehicleTypeId 3)
        for (var i = 0; i < 6; i++)
            list.Add(new TruckSpec(3, i == 5 ? 4 : 8, i < 3 ? 8 : 9, i < 3 ? 20.0m : 30.0m, i < 3 ? 20 : 40, i < 3 ? 6.0m : 12.1m, 2.35m, 2.5m));

        return list;
    }

    private sealed record TruckSpec(
        int VehicleTypeId,
        int BodyTypeId,
        int LoadCapacityId,
        decimal PayloadTons,
        int? ContainerFeet,
        decimal LengthM,
        decimal WidthM,
        decimal HeightM);

    private static async Task<ApplicationUser> EnsureStaffUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string phone,
        string address,
        string role,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                PhoneNumber = phone,
                Address = address,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var res = await userManager.CreateAsync(user, password);
            if (!res.Succeeded)
            {
                logger.LogWarning("Không thể tạo tài khoản {Email}: {Errors}",
                    email, string.Join("; ", res.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
