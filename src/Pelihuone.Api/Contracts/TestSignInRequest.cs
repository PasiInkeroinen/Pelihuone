using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Kirjautuminen testikäyttäjänä kehitysympäristössä (spec 015).
/// </summary>
/// <param name="Key">Testikäyttäjän tunnus.</param>
public sealed record TestSignInRequest(
    [property: JsonPropertyName("tunnus")] string? Key);
