using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Käyttäjä viittauksena: tunniste ja näyttönimi (sääntö 25).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="DisplayName">Näyttönimi tai puuttuu.</param>
public sealed record UserRefResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("nayttonimi")] string? DisplayName);
