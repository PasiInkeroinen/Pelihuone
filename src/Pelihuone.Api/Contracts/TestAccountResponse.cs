using Pelihuone.Application.Auth;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Testikäyttäjä kirjautumisnäkymää varten (spec 015). Osoitetta ei palauteta (kielto 8).
/// </summary>
/// <param name="Key">Tunnus.</param>
/// <param name="DisplayName">Näyttönimi.</param>
/// <param name="Role">Rooli: <c>opiskelija</c> tai <c>admin</c>.</param>
public sealed record TestAccountResponse(
    [property: JsonPropertyName("tunnus")] string Key,
    [property: JsonPropertyName("nayttonimi")] string DisplayName,
    [property: JsonPropertyName("rooli")] string Role)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="account">Testikäyttäjä.</param>
    /// <returns>Vastaus.</returns>
    public static TestAccountResponse From(TestAccount account) => new(account.Key, account.DisplayName, Wire.Role(account.Role));
}
