namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pyyntö pidentää varaus.
/// </summary>
/// <param name="BookingId">Varauksen tunniste.</param>
/// <param name="NewEnd">Uusi loppuhetki.</param>
public sealed record ExtendBookingCommand(Guid BookingId, DateTimeOffset NewEnd);
