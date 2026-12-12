using TruckLink.Models.Entities;

namespace TruckLink.Areas.Driver.ViewModels;

public class DriverWalletViewModel
{
    public decimal WalletBalance { get; set; }
    public decimal TotalTollApproved { get; set; }
    public decimal TotalPaidOut { get; set; }
    public int PendingTollCount { get; set; }
    public IReadOnlyList<DriverWalletTransaction> Transactions { get; set; } = Array.Empty<DriverWalletTransaction>();
    public IReadOnlyList<TripExpense> TollExpenses { get; set; } = Array.Empty<TripExpense>();
}
