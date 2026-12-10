using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Varaa-pyyntö (rajapinta.md, Kentät). Varaajaa ei lähetetä: se on istunnon käyttäjä.
/// </summary>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Start">Alkuhetki aikavyöhykkeen kanssa.</param>
/// <param name="End">Loppuhetki aikavyöhykkeen kanssa.</param>
/// <param name="Mode">Switchin käyttötapa: <c>tv</c> tai <c>kasikonsoli</c>.</param>
public sealed record BookStationRequest(
    [property: JsonPropertyName("pelipiste")] string? StationCode,
    [property: JsonPropertyName("alku")] string? Start,
    [property: JsonPropertyName("loppu")] string? End,
    [property: JsonPropertyName("kayttotapa")] string? Mode);
