using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Tapahtuma-pyyntö (rajapinta.md, Kentät).
/// </summary>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="Start">Alkuhetki aikavyöhykkeen kanssa.</param>
/// <param name="End">Loppuhetki aikavyöhykkeen kanssa.</param>
public sealed record OrganizeRoomEventRequest(
    [property: JsonPropertyName("nimi")] string? Name,
    [property: JsonPropertyName("kuvaus")] string? Description,
    [property: JsonPropertyName("alku")] string? Start,
    [property: JsonPropertyName("loppu")] string? End);
