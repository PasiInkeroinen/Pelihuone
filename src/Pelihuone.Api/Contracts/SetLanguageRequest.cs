using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Ilmoitusten kielen vaihto (spec 011).
/// </summary>
/// <param name="Language">Kieli: <c>fi</c> tai <c>en</c>.</param>
public sealed record SetLanguageRequest([property: JsonPropertyName("kieli")] string? Language);
