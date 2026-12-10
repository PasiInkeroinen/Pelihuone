using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelin asennus (tilaus X5).
/// </summary>
/// <param name="Platform">Alusta.</param>
/// <param name="Service">Palvelu, esim. Steam.</param>
/// <param name="OwnAccount">Pelataanko omalla tilillä.</param>
public sealed record InstallationDto(
    [property: JsonPropertyName("alusta")] string? Platform,
    [property: JsonPropertyName("palvelu")] string? Service,
    [property: JsonPropertyName("omaTili")] bool? OwnAccount);
