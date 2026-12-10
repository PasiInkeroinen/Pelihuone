namespace Pelihuone.Application.Events;

/// <summary>
/// Järjestetty tapahtuma ja sen perumat varaukset (spec 002 kriteeri 2).
/// </summary>
/// <param name="RoomEvent">Tapahtuma.</param>
/// <param name="CancelledBookings">Perutut varaukset alkuhetken ja pisteen mukaan.</param>
public sealed record OrganizedRoomEvent(RoomEventView RoomEvent, IReadOnlyList<CancelledBooking> CancelledBookings);
