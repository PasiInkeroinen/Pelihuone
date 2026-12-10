using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Kirjautunut käyttäjä: tunniste, näyttönimi ja rooli, ei sähköpostia (kielto 8).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="DisplayName">Näyttönimi.</param>
/// <param name="Role">Rooli: <c>opiskelija</c> tai <c>admin</c>.</param>
public sealed record AccountUserResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("nayttonimi")] string? DisplayName,
    [property: JsonPropertyName("rooli")] string Role);
