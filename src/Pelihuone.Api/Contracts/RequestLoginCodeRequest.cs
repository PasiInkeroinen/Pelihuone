using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Kirjautumiskoodin pyyntö.
/// </summary>
/// <param name="Email">Sähköpostiosoite.</param>
public sealed record RequestLoginCodeRequest([property: JsonPropertyName("sahkoposti")] string? Email);
