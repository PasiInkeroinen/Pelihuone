using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Onnistunut kirjautuminen: uusi istuntotunniste ja käyttäjä ilman sähköpostia (kielto 8).
/// </summary>
/// <param name="SessionToken">Istuntotunniste; palautetaan vain tässä, tallennetaan vain tiivisteenä.</param>
/// <param name="UserId">Käyttäjän tunniste.</param>
/// <param name="Role">Rooli.</param>
/// <param name="DisplayName">Näyttönimi tai <c>null</c>.</param>
public sealed record LoggedIn(string SessionToken, Guid UserId, Role Role, string? DisplayName);
