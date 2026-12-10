using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Kirjautumiskoodin tiivisteen syöte. Osoite on mukana, jotta toiselle osoitteelle lähetetty koodi ei kelpaa (spec 005 kriteeri 19).
/// </summary>
internal static class LoginCodeHash
{
    /// <summary>
    /// Muodostaa tiivistettävän arvon.
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <param name="code">Koodi.</param>
    /// <returns>Tiivistettävä arvo.</returns>
    internal static string Input(Email email, string code) => $"{email.Value}:{code.Trim()}";
}
