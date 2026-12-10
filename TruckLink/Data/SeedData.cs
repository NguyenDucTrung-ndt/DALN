using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TruckLink.Models.Entities;

namespace TruckLink.Data;

/// <summary>
/// Dữ liệu danh mục khởi tạo chuẩn (Roles và danh mục phương tiện/tải trọng).
/// Không tự tạo tài khoản Admin với mật khẩu mặc định không an toàn.
/// </summary>
public static class SeedData
{
    public static void ApplySeedData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IdentityRole>().HasData(
            new IdentityRole
            {
                Id = "role-driver-001",
                Name = "Driver",
                NormalizedName = "DRIVER",
                ConcurrencyStamp = "8b3c1a2e-1111-4a00-8000-000000000001"
            },
            new IdentityRole
            {
                Id = "role-shipper-002",
                Name = "Shipper",
                NormalizedName = "SHIPPER",
                ConcurrencyStamp = "8b3c1a2e-1111-4a00-8000-000000000002"
            },
            new IdentityRole
            {
                Id = "role-admin-003",
                Name = "Admin",
                NormalizedName = "ADMIN",
                ConcurrencyStamp = "8b3c1a2e-1111-4a00-8000-000000000003"
            },
            new IdentityRole
            {
                Id = "role-dispatcher-004",
                Name = "Dispatcher",
                NormalizedName = "DISPATCHER",
                ConcurrencyStamp = "8b3c1a2e-1111-4a00-8000-000000000004"
            }
        );

        modelBuilder.Entity<VehicleType>().HasData(
            new VehicleType { Id = 1, Code = "TRUCK", Name = "Xe tải", SupportsContainer = false, Description = "Xe tải thùng liền khối chở hàng thông thường và chuyên dụng", IsActive = true, DisplayOrder = 1 },
            new VehicleType { Id = 2, Code = "TRACTOR", Name = "Xe đầu kéo", SupportsContainer = true, Description = "Đầu kéo kéo sơ-mi rơ-moóc chở container 20ft/40ft hoặc hàng quá khổ", IsActive = true, DisplayOrder = 2 },
            new VehicleType { Id = 3, Code = "CONTAINER", Name = "Xe container", SupportsContainer = true, Description = "Phương tiện chuyên chở container tiêu chuẩn 20 feet / 40 feet", IsActive = true, DisplayOrder = 3 },
            new VehicleType { Id = 4, Code = "DUMP_TRUCK", Name = "Xe ben", SupportsContainer = false, Description = "Xe tự đổ chuyên chở vật liệu xây dựng, đất đá, cát", IsActive = true, DisplayOrder = 4 },
            new VehicleType { Id = 5, Code = "VAN_TRUCK", Name = "Xe bán tải / Van tải", SupportsContainer = false, Description = "Xe tải nhỏ linh hoạt giao nhận nội đô", IsActive = true, DisplayOrder = 5 }
        );

        modelBuilder.Entity<VehicleBodyType>().HasData(
            new VehicleBodyType { Id = 1, Code = "TARPAULIN", Name = "Mui bạt", Description = "Thùng khung phủ bạt linh hoạt chiều cao bốc dỡ", IsActive = true, DisplayOrder = 1 },
            new VehicleBodyType { Id = 2, Code = "CLOSED_BOX", Name = "Thùng kín", Description = "Thùng hộp kín chống mưa nắng và đảm bảo an ninh hàng hóa", IsActive = true, DisplayOrder = 2 },
            new VehicleBodyType { Id = 3, Code = "WING_VAN", Name = "Cánh dơi", Description = "Thùng mở cánh hai bên thuận tiện bốc xếp pallet bằng xe nâng", IsActive = true, DisplayOrder = 3 },
            new VehicleBodyType { Id = 4, Code = "REFRIGERATED", Name = "Đông lạnh", Description = "Thùng cách nhiệt gắn máy lạnh bảo quản thực phẩm, dược phẩm", IsActive = true, DisplayOrder = 4 },
            new VehicleBodyType { Id = 5, Code = "FLATBED", Name = "Xe sàn", Description = "Sàn phẳng không vách chở sắt thép, máy móc, kiện hàng cồng kềnh", IsActive = true, DisplayOrder = 5 },
            new VehicleBodyType { Id = 6, Code = "DUMP_BOX", Name = "Thùng ben", Description = "Thùng nâng thủy lực tự đổ vật liệu rời", IsActive = true, DisplayOrder = 6 },
            new VehicleBodyType { Id = 7, Code = "OPEN_BED", Name = "Thùng lửng", Description = "Thùng vách thấp mở bửng xung quanh", IsActive = true, DisplayOrder = 7 },
            new VehicleBodyType { Id = 8, Code = "CONTAINER_CHASSIS", Name = "Sơ-mi rơ-moóc Container", Description = "Khung xương hoặc sàn chở container 20ft / 40ft", IsActive = true, DisplayOrder = 8 }
        );

        modelBuilder.Entity<LoadCapacity>().HasData(
            new LoadCapacity { Id = 1, Label = "1 tấn", WeightTons = 1.00m, IsActive = true, DisplayOrder = 1 },
            new LoadCapacity { Id = 2, Label = "2 tấn", WeightTons = 2.00m, IsActive = true, DisplayOrder = 2 },
            new LoadCapacity { Id = 3, Label = "3.5 tấn", WeightTons = 3.50m, IsActive = true, DisplayOrder = 3 },
            new LoadCapacity { Id = 4, Label = "5 tấn", WeightTons = 5.00m, IsActive = true, DisplayOrder = 4 },
            new LoadCapacity { Id = 5, Label = "8 tấn", WeightTons = 8.00m, IsActive = true, DisplayOrder = 5 },
            new LoadCapacity { Id = 6, Label = "10 tấn", WeightTons = 10.00m, IsActive = true, DisplayOrder = 6 },
            new LoadCapacity { Id = 7, Label = "15 tấn", WeightTons = 15.00m, IsActive = true, DisplayOrder = 7 },
            new LoadCapacity { Id = 8, Label = "20 tấn", WeightTons = 20.00m, IsActive = true, DisplayOrder = 8 },
            new LoadCapacity { Id = 9, Label = "30 tấn", WeightTons = 30.00m, IsActive = true, DisplayOrder = 9 }
        );

        var seedPricingDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        modelBuilder.Entity<PricingRule>().HasData(
            new PricingRule { Id = 1, Name = "Xe tải nhỏ / Van tải (0.5 - 2 tấn)", VehicleTypeId = 5, BodyTypeId = null, MinPayloadTons = 0.50m, MaxPayloadTons = 2.00m, BaseFare = 400_000m, PricePerKm = 14_000m, ColdChainSurchargePercent = 0m, IsActive = true, UpdatedAt = seedPricingDate },
            new PricingRule { Id = 2, Name = "Xe tải nhẹ & trung (1 - 5 tấn)", VehicleTypeId = 1, BodyTypeId = null, MinPayloadTons = 1.00m, MaxPayloadTons = 5.00m, BaseFare = 700_000m, PricePerKm = 19_000m, ColdChainSurchargePercent = 0m, IsActive = true, UpdatedAt = seedPricingDate },
            new PricingRule { Id = 3, Name = "Xe tải nặng (5.1 - 10 tấn)", VehicleTypeId = 1, BodyTypeId = null, MinPayloadTons = 5.10m, MaxPayloadTons = 10.00m, BaseFare = 1_100_000m, PricePerKm = 26_000m, ColdChainSurchargePercent = 0m, IsActive = true, UpdatedAt = seedPricingDate },
            new PricingRule { Id = 4, Name = "Xe tải siêu trọng (10.1 - 25 tấn)", VehicleTypeId = 1, BodyTypeId = null, MinPayloadTons = 10.10m, MaxPayloadTons = 25.00m, BaseFare = 1_600_000m, PricePerKm = 34_000m, ColdChainSurchargePercent = 0m, IsActive = true, UpdatedAt = seedPricingDate },
            new PricingRule { Id = 5, Name = "Xe tải đông lạnh bảo ôn (1 - 15 tấn)", VehicleTypeId = 1, BodyTypeId = 4, MinPayloadTons = 1.00m, MaxPayloadTons = 15.00m, BaseFare = 1_200_000m, PricePerKm = 28_000m, ColdChainSurchargePercent = 20.00m, IsActive = true, UpdatedAt = seedPricingDate },
            new PricingRule { Id = 6, Name = "Xe ben chở vật liệu (2 - 25 tấn)", VehicleTypeId = 4, BodyTypeId = 6, MinPayloadTons = 2.00m, MaxPayloadTons = 25.00m, BaseFare = 900_000m, PricePerKm = 25_000m, ColdChainSurchargePercent = 0m, IsActive = true, UpdatedAt = seedPricingDate },
            new PricingRule { Id = 7, Name = "Xe đầu kéo sơ-mi rơ-moóc (10 - 40 tấn)", VehicleTypeId = 2, BodyTypeId = null, MinPayloadTons = 10.00m, MaxPayloadTons = 40.00m, BaseFare = 2_200_000m, PricePerKm = 38_000m, ColdChainSurchargePercent = 0m, IsActive = true, UpdatedAt = seedPricingDate },
            new PricingRule { Id = 8, Name = "Xe Container 20ft / 40ft (15 - 40 tấn)", VehicleTypeId = 3, BodyTypeId = null, MinPayloadTons = 15.00m, MaxPayloadTons = 40.00m, BaseFare = 2_500_000m, PricePerKm = 42_000m, ColdChainSurchargePercent = 0m, IsActive = true, UpdatedAt = seedPricingDate }
        );
    }
}
