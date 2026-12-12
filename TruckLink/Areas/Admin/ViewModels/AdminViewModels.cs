using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Admin.ViewModels;

public class AdminDashboardViewModel
{
    public int SelectedDays { get; set; } = 14;

    public int TotalDrivers { get; set; }
    public int TotalShippers { get; set; }
    public int TotalVehicles { get; set; }
    public int TotalShipments { get; set; }
    public int OpenShipments { get; set; }
    public int InTransitShipments { get; set; }
    public int CompletedShipments { get; set; }
    public int PendingVerifications { get; set; }
    public int OpenComplaints { get; set; }

    public int TodayShipments { get; set; }
    public int VerifiedVehicles { get; set; }
    public int ActiveDrivers { get; set; }
    public int PendingDriversCount { get; set; }
    public int PendingVehiclesCount { get; set; }
    public int DisputedOrCancelledShipments { get; set; }
    public double CompletionRatePercent { get; set; }
    public int? AverageDeliveryMinutes { get; set; }
    public decimal AverageDistanceKm { get; set; }
    public decimal TotalWeightTons { get; set; }
    public decimal TotalVolumeM3 { get; set; }

    // Model A TMS Fleet & Financial KPIs
    public int ReadyVehiclesCount { get; set; }
    public int OnTripVehiclesCount { get; set; }
    public int MaintenanceVehiclesCount { get; set; }
    public int ExpiringDocsCount { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public decimal MonthlyProfit { get; set; }
    public int UnpaidInvoicesCount { get; set; }

    public IReadOnlyList<string> DailyLabels { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> DailyShipmentCounts { get; set; } = Array.Empty<int>();
    public IReadOnlyList<int> DailyCompletedCounts { get; set; } = Array.Empty<int>();
    public IReadOnlyList<int> DailyOpenOrIssueCounts { get; set; } = Array.Empty<int>();
    public IReadOnlyList<string> StatusLabels { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> StatusCounts { get; set; } = Array.Empty<int>();

    public IReadOnlyList<Shipment> ActiveShipments { get; set; } = Array.Empty<Shipment>();
    public IReadOnlyList<AdminMapMarkerItem> MapMarkers { get; set; } = Array.Empty<AdminMapMarkerItem>();

    public IReadOnlyList<Models.Entities.Driver> PendingDrivers { get; set; } = Array.Empty<Models.Entities.Driver>();
    public IReadOnlyList<Vehicle> PendingVehicles { get; set; } = Array.Empty<Vehicle>();
}

public class AdminMapMarkerItem
{
    public int ShipmentId { get; set; }
    public string ShipmentCode { get; set; } = string.Empty;
    public string? LicensePlate { get; set; }
    public string? DriverName { get; set; }
    public string PickupProvince { get; set; } = string.Empty;
    public string DeliveryProvince { get; set; } = string.Empty;
    public decimal Lat { get; set; }
    public decimal Lng { get; set; }
    public decimal? DeliveryLat { get; set; }
    public decimal? DeliveryLng { get; set; }
    public string StatusGroup { get; set; } = "open";
    public string StatusLabel { get; set; } = string.Empty;
    public decimal? DistanceKm { get; set; }
}

public class AdminSidebarBadgesViewModel
{
    public string CurrentController { get; set; } = string.Empty;
    public string CurrentAction { get; set; } = string.Empty;
    public bool IsMobile { get; set; }
    public bool IsAdminOnly { get; set; }
    public int PendingDriversCount { get; set; }
    public int PendingVehiclesCount { get; set; }
    public int OpenShipmentsCount { get; set; }
    public int OpenComplaintsCount { get; set; }
    public int ExpiringAlertsCount { get; set; }
    public int UnpaidInvoicesCount { get; set; }
    public int PendingTollApprovalsCount { get; set; }
    public int PendingSlaReviewsCount { get; set; }
}

public class VehicleCatalogIndexViewModel
{
    public IReadOnlyList<VehicleType> VehicleTypes { get; set; } = Array.Empty<VehicleType>();
    public IReadOnlyList<VehicleBodyType> BodyTypes { get; set; } = Array.Empty<VehicleBodyType>();
    public IReadOnlyList<LoadCapacity> LoadCapacities { get; set; } = Array.Empty<LoadCapacity>();
}

public class AdminCreateDriverViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên tài xế.")]
    [StringLength(150)]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email đăng nhập.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [Display(Name = "Email nội bộ")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone]
    [StringLength(20)]
    [Display(Name = "Số điện thoại")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu ban đầu.")]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu cấp ban đầu")]
    public string Password { get; set; } = "Driver@2026!";

    [StringLength(30)]
    [Display(Name = "Mã nhân viên (để trống để tự cấp)")]
    public string? EmployeeCode { get; set; }

    [StringLength(20)]
    [Display(Name = "Số CCCD")]
    public string? IdentityNumber { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số GPLX.")]
    [StringLength(30)]
    [Display(Name = "Số GPLX")]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn hạng GPLX.")]
    [Display(Name = "Hạng GPLX")]
    public string LicenseClass { get; set; } = "C";

    [Required(ErrorMessage = "Vui lòng nhập ngày hết hạn GPLX.")]
    [Display(Name = "Ngày hết hạn GPLX")]
    public DateOnly LicenseExpiryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(2));

    [Range(0, 60)]
    [Display(Name = "Số năm kinh nghiệm")]
    public int? YearsOfExperience { get; set; } = 3;

    [Required(ErrorMessage = "Vui lòng chọn bãi xe / chi nhánh.")]
    [Display(Name = "Bãi xe trực thuộc")]
    public string BaseDepot { get; set; } = "TP. Hồ Chí Minh";

    [Range(0, 100_000_000)]
    [Display(Name = "Lương cơ bản (VNĐ/tháng)")]
    public decimal BaseSalary { get; set; } = 10_500_000m;

    [Range(0, 10_000_000)]
    [Display(Name = "Phụ cấp mỗi chuyến (VNĐ)")]
    public decimal TripAllowanceRate { get; set; } = 400_000m;

    public IEnumerable<SelectListItem> Depots { get; set; } = Array.Empty<SelectListItem>();
}

public class AdminVehicleFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập biển số xe.")]
    [StringLength(20)]
    [Display(Name = "Biển số xe")]
    public string LicensePlate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại phương tiện.")]
    [Display(Name = "Loại xe")]
    public int VehicleTypeId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn kiểu thùng xe.")]
    [Display(Name = "Kiểu thùng")]
    public int BodyTypeId { get; set; }

    [Display(Name = "Mức tải trọng tham khảo")]
    public int? LoadCapacityId { get; set; }

    [Required]
    [Range(0.5, 100)]
    [Display(Name = "Tải trọng (tấn)")]
    public decimal PayloadCapacityTons { get; set; } = 5m;

    [Display(Name = "Kích thước Container (feet)")]
    public int? ContainerSizeFeet { get; set; }

    [Display(Name = "Dài thùng (m)")]
    public decimal? LengthMeters { get; set; }

    [Display(Name = "Rộng thùng (m)")]
    public decimal? WidthMeters { get; set; }

    [Display(Name = "Cao thùng (m)")]
    public decimal? HeightMeters { get; set; }

    [Display(Name = "Hãng xe")]
    [StringLength(100)]
    public string? Brand { get; set; }

    [Display(Name = "Năm sản xuất")]
    [Range(1990, 2100)]
    public int? ManufactureYear { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn bãi xe.")]
    [Display(Name = "Bãi xe quản lý")]
    public string HomeDepot { get; set; } = "TP. Hồ Chí Minh";

    [Display(Name = "Số km ODO hiện tại")]
    [Range(0, 5_000_000)]
    public int CurrentOdometerKm { get; set; }

    [Display(Name = "Hạn đăng kiểm")]
    public DateOnly? InspectionExpiryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddMonths(12));

    [Display(Name = "Tài xế phụ trách chính (tùy chọn)")]
    public int? DriverId { get; set; }

    [Display(Name = "Trạng thái vận hành")]
    public VehicleOperationalStatus OperationalStatus { get; set; } = VehicleOperationalStatus.Ready;

    public IEnumerable<SelectListItem> VehicleTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> BodyTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> LoadCapacities { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Drivers { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Depots { get; set; } = Array.Empty<SelectListItem>();
}

public class AdminDispatchViewModel
{
    public string? ProvinceFilter { get; set; }
    public int? SelectedId { get; set; }
    public IReadOnlyList<Shipment> OpenShipments { get; set; } = Array.Empty<Shipment>();
    public Shipment? SelectedShipment { get; set; }
    public string? RowVersionBase64 { get; set; }
    public IReadOnlyList<DispatchVehicleCandidate> VehicleCandidates { get; set; } = Array.Empty<DispatchVehicleCandidate>();
    public IReadOnlyList<DispatchDriverCandidate> DriverCandidates { get; set; } = Array.Empty<DispatchDriverCandidate>();
}

public class AdminScheduleRow
{
    public Vehicle Vehicle { get; set; } = null!;
    public IReadOnlyDictionary<DateOnly, List<Shipment>> TripsByDay { get; set; } = new Dictionary<DateOnly, List<Shipment>>();
}

public class AdminScheduleViewModel
{
    public DateOnly StartDate { get; set; }
    public string? DepotFilter { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalVehicles { get; set; }
    public IReadOnlyList<DateOnly> Days { get; set; } = Array.Empty<DateOnly>();
    public IReadOnlyList<AdminScheduleRow> Rows { get; set; } = Array.Empty<AdminScheduleRow>();
}

public class AdminMaintenanceViewModel
{
    public MaintenanceStatus? StatusFilter { get; set; }
    public string? Keyword { get; set; }
    public int VehiclesInMaintenanceCount { get; set; }
    public int ExpiringInspectionCount { get; set; }
    public int ExpiringLicenseCount { get; set; }
    public decimal MonthlyMaintenanceCost { get; set; }

    public IReadOnlyList<Vehicle> ExpiringVehicles { get; set; } = Array.Empty<Vehicle>();
    public IReadOnlyList<Models.Entities.Driver> ExpiringDrivers { get; set; } = Array.Empty<Models.Entities.Driver>();
    public IReadOnlyList<VehicleMaintenance> Tickets { get; set; } = Array.Empty<VehicleMaintenance>();
    public IEnumerable<SelectListItem> VehiclesList { get; set; } = Array.Empty<SelectListItem>();
}

public class AdminTripFinanceRow
{
    public Shipment Shipment { get; set; } = null!;
    public decimal Revenue { get; set; }
    public decimal Expenses { get; set; }
    public decimal Profit => Revenue - Expenses;
}

public class AdminFinanceOverviewViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalTripExpenses { get; set; }
    public decimal TotalMaintenanceCost { get; set; }
    public decimal NetProfit { get; set; }
    public decimal UnpaidReceivables { get; set; }
    public IReadOnlyList<AdminTripFinanceRow> TripRows { get; set; } = Array.Empty<AdminTripFinanceRow>();
}

public class AdminInvoicesViewModel
{
    public PaymentStatus? StatusFilter { get; set; }
    public string? Keyword { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal TotalCollected { get; set; }
    public decimal TotalOutstanding => TotalBilled - TotalCollected;
    public IReadOnlyList<Invoice> Invoices { get; set; } = Array.Empty<Invoice>();
}

public class AdminSettlementsViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalPayrollAmount { get; set; }
    public int PaidCount { get; set; }
    public IReadOnlyList<DriverSettlement> Settlements { get; set; } = Array.Empty<DriverSettlement>();
}

public class AdminPricingViewModel
{
    public IReadOnlyList<PricingRule> Rules { get; set; } = Array.Empty<PricingRule>();
}

public class AdminTollApprovalsViewModel
{
    public ExpenseApprovalStatus? StatusFilter { get; set; }
    public int PendingCount { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal ApprovedTotalAmount { get; set; }
    public decimal TotalWalletLiability { get; set; }
    public IReadOnlyList<TripExpense> TollExpenses { get; set; } = Array.Empty<TripExpense>();
    public IReadOnlyList<Models.Entities.Driver> DriversWithBalance { get; set; } = Array.Empty<Models.Entities.Driver>();
    public IReadOnlyList<DriverWalletTransaction> RecentWalletTransactions { get; set; } = Array.Empty<DriverWalletTransaction>();
}

public class AdminSlaReviewsViewModel
{
    public DeliverySlaStatus? StatusFilter { get; set; }
    public int PendingReviewCount { get; set; }
    public int PenalizedCount { get; set; }
    public int WaivedCount { get; set; }
    public int EarlyCount { get; set; }
    public decimal TotalEarlyBonuses { get; set; }
    public decimal TotalPenalties { get; set; }
    public IReadOnlyList<Shipment> Shipments { get; set; } = Array.Empty<Shipment>();
}
