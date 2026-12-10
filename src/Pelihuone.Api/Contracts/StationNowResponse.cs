using Pelihuone.Application.Availability;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Saatavuus nyt yhdelle pelipisteelle (rajapinta.md, Saatavuus nyt). Näyttönimi vain kirjautuneelle (sääntö 25).
/// </summary>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Platform">Alusta.</param>
/// <param name="Status">Pisteen tila.</param>
/// <param name="IsFree">Onko piste vapaa nyt.</param>
/// <param name="FreeUntil">Vapaana tähän asti.</param>
/// <param name="BusyUntil">Varattuna tähän asti.</param>
/// <param name="DisplayName">Nykyisen varaajan näyttönimi.</param>
/// <param name="RoomEvent">Käynnissä olevan tapahtuman nimi.</param>
public sealed record StationNowResponse(
    [property: JsonPropertyName("pelipiste")] string StationCode,
    [property: JsonPropertyName("alusta")] string Platform,
    [property: JsonPropertyName("tila")] string Status,
    [property: JsonPropertyName("vapaa")] bool IsFree,
    [property: JsonPropertyName("vapaaAsti")] string? FreeUntil,
    [property: JsonPropertyName("varattuAsti")] string? BusyUntil,
    [property: JsonPropertyName("nayttonimi")] string? DisplayName,
    [property: JsonPropertyName("tapahtuma")] string? RoomEvent)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="station">Pisteen tilanne.</param>
    /// <returns>Vastaus.</returns>
    public static StationNowResponse From(StationNow station) => new(
        station.StationCode,
        Wire.Platform(station.Platform),
        Wire.StationStatus(station.Status),
        station.IsFree,
        station.FreeUntil is null ? null : Wire.Instant(station.FreeUntil.Value),
        station.BusyUntil is null ? null : Wire.Instant(station.BusyUntil.Value),
        station.BookerDisplayName,
        station.RoomEventName);
}
