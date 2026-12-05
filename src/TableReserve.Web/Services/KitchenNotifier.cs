using TableReserve.Core.Models;

namespace TableReserve.Web.Services;

/// <summary>
/// Subscribes to ReservationService.ReservationConfirmed. In M1 the "kitchen" is the log;
/// in M2 this becomes a Service Bus message published by the Reservation service.
/// </summary>
public class KitchenNotifier
{
    private readonly ILogger<KitchenNotifier> _logger;

    public KitchenNotifier(ILogger<KitchenNotifier> logger) => _logger = logger;

    public void OnReservationConfirmed(object? sender, ReservationConfirmedEventArgs e) =>
        _logger.LogInformation(
            "Kitchen notified: reservation {Id} for {Party} on {Date} (table {Table}, slot {Slot})",
            e.Reservation.Id, e.Reservation.PartySize, e.Reservation.Date,
            e.Reservation.DiningTableId, e.Reservation.TimeSlotId);
}
