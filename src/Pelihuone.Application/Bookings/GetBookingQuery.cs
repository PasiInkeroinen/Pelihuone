namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pyyntö lukea yksi varaus.
/// </summary>
/// <param name="BookingId">Varauksen tunniste.</param>
public sealed record GetBookingQuery(Guid BookingId);
