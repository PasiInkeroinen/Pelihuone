using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Päivän käyttöaste kaikkien pisteiden yli (spec 012).
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Booked">Pisteiden varattu aika yhteensä, minuutteina.</param>
/// <param name="Open">Huoneen aukiolo, minuutteina.</param>
/// <param name="Percent">Käyttöaste prosentteina tai puuttuu suljettuna päivänä.</param>
public sealed record DayUsageResponse(
    [property: JsonPropertyName("paiva")] string Day,
    [property: JsonPropertyName("varattu")] int Booked,
    [property: JsonPropertyName("aukiolo")] int Open,
    [property: JsonPropertyName("kayttoaste")] decimal? Percent);
