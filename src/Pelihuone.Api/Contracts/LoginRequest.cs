using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Kirjautuminen koodilla.
/// </summary>
/// <param name="Email">Sähköpostiosoite.</param>
/// <param name="Code">Koodi.</param>
public sealed record LoginRequest(
    [property: JsonPropertyName("sahkoposti")] string? Email,
    [property: JsonPropertyName("koodi")] string? Code);
