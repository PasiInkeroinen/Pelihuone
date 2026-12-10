using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Shared;

/// <summary>
/// Roolien tarkistukset. Toteuttaa säännön 20: vierailija lukee, opiskelija varaa itselleen, admin hallinnoi.
/// </summary>
internal static class Permissions
{
    /// <summary>
    /// Vaatii kirjautuneen käyttäjän (opiskelija tai admin).
    /// </summary>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    /// <returns>Käyttäjän tunniste tai sääntövirhe <c>kirjautuminen-puuttuu</c>.</returns>
    internal static Result<Guid> RequireUser(ICurrentUser currentUser)
    {
        if (currentUser.UserId is null || currentUser.Role == Role.Visitor)
        {
            return Result<Guid>.Fail(new RuleViolation(RuleCodes.AuthenticationRequired, "Kirjaudu sisään."));
        }

        return Result<Guid>.Ok(currentUser.UserId.Value);
    }

    /// <summary>
    /// Vaatii adminin.
    /// </summary>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    /// <returns>Adminin tunniste tai sääntövirhe <c>kirjautuminen-puuttuu</c> tai <c>ei-oikeutta</c>.</returns>
    internal static Result<Guid> RequireAdmin(ICurrentUser currentUser)
    {
        Result<Guid> user = RequireUser(currentUser);
        if (user.IsFailure)
        {
            return user;
        }

        if (currentUser.Role != Role.Admin)
        {
            return Result<Guid>.Fail(Forbidden("Vain admin voi tehdä tämän."));
        }

        return user;
    }

    /// <summary>
    /// Kertoo, saako pyynnön tekijä nähdä näyttönimiä (sääntö 25: kirjautumaton ei näe nimiä).
    /// </summary>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    /// <returns>Tosi, jos tekijä on kirjautunut.</returns>
    internal static bool SeesNames(ICurrentUser currentUser) =>
        currentUser.UserId is not null && currentUser.Role != Role.Visitor;

    /// <summary>
    /// Luo sääntövirheen <c>ei-oikeutta</c>.
    /// </summary>
    /// <param name="message">Viesti asiakkaan sanoin.</param>
    /// <returns>Sääntövirhe.</returns>
    internal static RuleViolation Forbidden(string message) => new(RuleCodes.Forbidden, message);

    /// <summary>
    /// Luo sääntövirheen <c>ei-loydy</c>.
    /// </summary>
    /// <param name="message">Viesti asiakkaan sanoin.</param>
    /// <returns>Sääntövirhe.</returns>
    internal static RuleViolation NotFound(string message) => new(RuleCodes.NotFound, message);
}
