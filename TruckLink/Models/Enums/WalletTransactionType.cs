namespace TruckLink.Models.Enums;

/// <summary>
/// Loại giao dịch trong sổ cái Ví tài xế công ty.
/// </summary>
public enum WalletTransactionType : byte
{
    TollReimbursement = 0,
    Payout = 1,
    ManualAdjustment = 2
}
