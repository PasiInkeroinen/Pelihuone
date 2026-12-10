using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Kehitysympäristön testikäyttäjä konfiguraatiosta (spec 015, ADR 0009). Kirjautuu tunnuksella ilman koodia.
/// </summary>
/// <param name="Key">Tunnus, jolla kirjaudutaan, esim. <c>admin</c>.</param>
/// <param name="DisplayName">Näyttönimi, joka asetetaan ensimmäisessä kirjautumisessa.</param>
/// <param name="Role">Rooli, joka palautetaan jokaisessa testikirjautumisessa.</param>
public sealed record TestAccount(string Key, string DisplayName, Role Role)
{
    /// <summary>Varattu alue (RFC 2606): osoite ei voi kuulua kenellekään, eikä sillä voi pyytää koodia (ADR 0009).</summary>
    public const string EmailDomain = "testikayttaja.invalid";

    /// <summary>
    /// Testikäyttäjän osoite, jolla käyttäjä löytyy seuraavalla kerralla. Osoitetta ei näytetä missään (kielto 8).
    /// </summary>
    /// <returns>Osoite tai sääntövirhe, jos tunnus ei kelpaa osoitteen alkuosaksi.</returns>
    public Result<Email> Email() => Domain.Users.Email.Create($"{Key}@{EmailDomain}");
}
