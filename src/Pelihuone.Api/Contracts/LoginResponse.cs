using Pelihuone.Application.Auth;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Onnistunut kirjautuminen: istuntotunniste otsaketta <c>Authorization: Bearer</c> varten ja käyttäjä (ADR 0003).
/// </summary>
/// <param name="SessionToken">Istuntotunniste.</param>
/// <param name="User">Käyttäjä.</param>
public sealed record LoginResponse(
    [property: JsonPropertyName("istunto")] string SessionToken,
    [property: JsonPropertyName("kayttaja")] AccountUserResponse User)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="loggedIn">Kirjautuminen.</param>
    /// <returns>Vastaus.</returns>
    public static LoginResponse From(LoggedIn loggedIn) =>
        new(loggedIn.SessionToken, new AccountUserResponse(loggedIn.UserId, loggedIn.DisplayName, Wire.Role(loggedIn.Role)));
}
