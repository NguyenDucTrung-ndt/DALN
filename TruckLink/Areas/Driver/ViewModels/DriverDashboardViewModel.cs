using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Driver.ViewModels;

public class DriverDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string? BaseDepot { get; set; }
    public string? LicenseClass { get; set; }
    public string? AvatarUrl { get; set; }
    public AccountVerificationStatus VerificationStatus { get; set; }
    public string? RejectionReason { get; set; }
    public int ActiveTripsCount { get; set; }
    public int PendingConfirmCount { get; set; }
    public int CompletedTripsCount { get; set; }
    public int TotalVehiclesCount { get; set; }
    public int VerifiedVehiclesCount { get; set; }
    public decimal AverageRating { get; set; }
    public decimal WalletBalance { get; set; }
    public int PendingTollCount { get; set; }

    public IReadOnlyList<Shipment> RecentAssignedTrips { get; set; } = Array.Empty<Shipment>();
    public IReadOnlyList<Notification> RecentNotifications { get; set; } = Array.Empty<Notification>();
}
