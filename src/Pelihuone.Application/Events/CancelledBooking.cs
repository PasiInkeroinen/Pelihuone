namespace Pelihuone.Application.Events;

/// <summary>
/// Tapahtuman peruma varaus, joka palautetaan adminille listana (spec 002). Varaaja saa ilmoituksen jonon kautta (spec 011, ADR 0007).
/// Varaaja näkyy vain tunnisteena (spec 002 kriteeri 27).
/// </summary>
/// <param name="BookingId">Varauksen tunniste.</param>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="UserId">Varaajan tunniste.</param>
public sealed record CancelledBooking(Guid BookingId, string StationCode, DateTimeOffset Start, DateTimeOffset End, Guid UserId);
