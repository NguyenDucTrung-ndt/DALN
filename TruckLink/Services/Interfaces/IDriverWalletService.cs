using TruckLink.Models.Enums;

namespace TruckLink.Services.Interfaces;

public sealed record WalletActionResult(bool Succeeded, string Message);

public interface IDriverWalletService
{
    Task<WalletActionResult> ApproveTollExpenseAsync(
        int expenseId,
        string reviewerUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<WalletActionResult> RejectTollExpenseAsync(
        int expenseId,
        string reviewerUserId,
        string rejectionReason,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<WalletActionResult> PayoutDriverWalletAsync(
        int driverId,
        decimal amount,
        string adminUserId,
        string? note,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<WalletActionResult> WaiveLatePenaltyAsync(
        int shipmentId,
        PenaltyWaiveReasonCategory category,
        string reason,
        string reviewerUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<WalletActionResult> ConfirmLatePenaltyAsync(
        int shipmentId,
        decimal penaltyAmount,
        string reviewerUserId,
        string? note,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
