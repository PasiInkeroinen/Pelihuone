using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Availability;

/// <summary>
/// Yhden pelipisteen tilanne juuri nyt (rajapinta.md, Saatavuus nyt).
/// </summary>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Platform">Alusta.</param>
/// <param name="Status">Pisteen tila.</param>
/// <param name="IsFree">Voiko pisteelle mennä nyt.</param>
/// <param name="FreeUntil">Vapaana tähän hetkeen asti, jos piste on vapaa.</param>
/// <param name="BusyUntil">Varattuna tähän hetkeen asti, jos piste on varattu.</param>
/// <param name="BookerDisplayName">Nykyisen varaajan näyttönimi; vain kirjautuneelle (sääntö 25).</param>
/// <param name="RoomEventName">Käynnissä olevan tapahtuman nimi tai <c>null</c>.</param>
public sealed record StationNow(
    string StationCode,
    Platform Platform,
    StationStatus Status,
    bool IsFree,
    DateTimeOffset? FreeUntil,
    DateTimeOffset? BusyUntil,
    string? BookerDisplayName,
    string? RoomEventName);
