using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelipisteen käyttöaste jaksolla (spec 012).
/// </summary>
/// <param name="StationCode">Tunnus.</param>
/// <param name="Booked">Varattu, minuutteina.</param>
/// <param name="Open">Aukiolo, minuutteina.</param>
/// <param name="Percent">Käyttöaste prosentteina tai puuttuu.</param>
public sealed record StationUsageResponse(
    [property: JsonPropertyName("pelipiste")] string StationCode,
    [property: JsonPropertyName("varattu")] int Booked,
    [property: JsonPropertyName("aukiolo")] int Open,
    [property: JsonPropertyName("kayttoaste")] decimal? Percent);
