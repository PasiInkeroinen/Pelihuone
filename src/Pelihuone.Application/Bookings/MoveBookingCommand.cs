using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pyyntö siirtää varaus. Puuttuva kenttä pysyy ennallaan.
/// </summary>
/// <param name="BookingId">Varauksen tunniste.</param>
/// <param name="StationCode">Uusi pelipiste tai <c>null</c>.</param>
/// <param name="Start">Uusi alku tai <c>null</c>.</param>
/// <param name="End">Uusi loppu tai <c>null</c>.</param>
/// <param name="Mode">Uusi käyttötapa tai <c>null</c> (sama piste: entinen käyttötapa).</param>
public sealed record MoveBookingCommand(Guid BookingId, string? StationCode, DateTimeOffset? Start, DateTimeOffset? End, SwitchMode? Mode);
