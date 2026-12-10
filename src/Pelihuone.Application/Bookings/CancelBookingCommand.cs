namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pyyntö perua varaus.
/// </summary>
/// <param name="BookingId">Varauksen tunniste.</param>
public sealed record CancelBookingCommand(Guid BookingId);
