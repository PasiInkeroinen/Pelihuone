using Pelihuone.Application.Availability;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Yhden pelipisteen varatut välit päivänä.
/// </summary>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Platform">Alusta.</param>
/// <param name="Status">Pisteen tila.</param>
/// <param name="Booked">Varatut välit.</param>
public sealed record StationDayResponse(
    [property: JsonPropertyName("pelipiste")] string StationCode,
    [property: JsonPropertyName("alusta")] string Platform,
    [property: JsonPropertyName("tila")] string Status,
    [property: JsonPropertyName("varatut")] IReadOnlyList<BookedSlotResponse> Booked)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="station">Pisteen päivä.</param>
    /// <returns>Vastaus.</returns>
    public static StationDayResponse From(StationDay station) => new(
        station.StationCode,
        Wire.Platform(station.Platform),
        Wire.StationStatus(station.Status),
        station.Booked.Select(BookedSlotResponse.From).ToList());
}
