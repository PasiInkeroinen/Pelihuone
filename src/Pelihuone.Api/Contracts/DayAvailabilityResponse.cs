using Pelihuone.Application.Availability;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Päivän saatavuus (rajapinta.md, Saatavuus päivälle).
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Opens">Avaushetki; puuttuu suljettuna päivänä.</param>
/// <param name="Closes">Sulkemishetki; puuttuu suljettuna päivänä.</param>
/// <param name="EarliestStart">Aikaisin hetki, jolloin varaus voi nyt alkaa (ADR 0010).</param>
/// <param name="Stations">Pelipisteet ja varatut välit.</param>
/// <param name="RoomEvents">Tapahtumat.</param>
public sealed record DayAvailabilityResponse(
    [property: JsonPropertyName("paiva")] string Day,
    [property: JsonPropertyName("aukeaa")] string? Opens,
    [property: JsonPropertyName("sulkeutuu")] string? Closes,
    [property: JsonPropertyName("aikaisinAlku")] string EarliestStart,
    [property: JsonPropertyName("pelipisteet")] IReadOnlyList<StationDayResponse> Stations,
    [property: JsonPropertyName("tapahtumat")] IReadOnlyList<RoomEventResponse> RoomEvents)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="day">Päivän saatavuus.</param>
    /// <returns>Vastaus.</returns>
    public static DayAvailabilityResponse From(DayAvailability day) => new(
        Wire.Day(day.Day),
        day.Opens is null ? null : Wire.Instant(day.Opens.Value),
        day.Closes is null ? null : Wire.Instant(day.Closes.Value),
        Wire.Instant(day.EarliestStart),
        day.Stations.Select(StationDayResponse.From).ToList(),
        day.RoomEvents.Select(RoomEventResponse.From).ToList());
}
