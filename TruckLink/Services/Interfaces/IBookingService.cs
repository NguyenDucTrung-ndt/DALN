namespace TruckLink.Services.Interfaces;

public interface IBookingService
{
    Task<BookingAcceptResult> AcceptShipmentAsync(
        int shipmentId,
        int vehicleId,
        string driverUserId,
        byte[]? expectedRowVersion = null,
        CancellationToken cancellationToken = default);
}

public record BookingAcceptResult(bool Succeeded, string Message, int? BookingId = null);
