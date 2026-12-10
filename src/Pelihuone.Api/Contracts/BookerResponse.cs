using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Varaaja vastauksessa: vain tunniste ja näyttönimi, ei koskaan sähköpostia (kielto 8).
/// </summary>
/// <param name="Id">Käyttäjän tunniste.</param>
/// <param name="DisplayName">Näyttönimi.</param>
public sealed record BookerResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("nayttonimi")] string? DisplayName);
