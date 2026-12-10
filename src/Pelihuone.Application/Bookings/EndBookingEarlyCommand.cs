namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pyyntö lopettaa käynnissä oleva varaus etuajassa.
/// </summary>
/// <param name="BookingId">Varauksen tunniste.</param>
public sealed record EndBookingEarlyCommand(Guid BookingId);
