namespace Pelihuone.Application.Availability;

/// <summary>
/// Varattu väli päivän saatavuudessa. Varaaja näkyy vain näyttönimenä ja vain kirjautuneelle (sääntö 25).
/// </summary>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="DisplayName">Varaajan näyttönimi tai <c>null</c>.</param>
/// <param name="UsesSharedTv">Varaako väli yhteisen TV:n (sääntö 17).</param>
/// <param name="BookingId">Varauksen tunniste adminille ja varaajalle itselleen, muille <c>null</c> (sääntö 21, spec 014).</param>
public sealed record BookedSlot(DateTimeOffset Start, DateTimeOffset End, string? DisplayName, bool UsesSharedTv, Guid? BookingId);
