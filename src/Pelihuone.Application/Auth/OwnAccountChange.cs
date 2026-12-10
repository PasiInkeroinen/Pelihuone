using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Yhteinen kulku oman tilin muutoksille: vain kirjautunut (sääntö 20), muutos ja oma tili vastauksena.
/// </summary>
internal static class OwnAccountChange
{
    /// <summary>
    /// Ajaa muutoksen omalle käyttäjälle yhdessä yksikössä.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Huoneen säännöt näkymää varten.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    /// <param name="change">Muutos.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Oma tili tai sääntövirhe.</returns>
    internal static Task<Result<OwnAccountView>> RunAsync(
        IUserRepository users,
        IRoomRepository rooms,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        Func<User, Result> change,
        CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<OwnAccountView>.Fail(userId.Violation));
        }

        return unitOfWork.RunAsync(async () =>
        {
            User? user = await users.FindByIdAsync(userId.Value, cancellationToken);
            if (user is null)
            {
                return Result<OwnAccountView>.Fail(new RuleViolation(RuleCodes.AuthenticationRequired, "Kirjaudu sisään."));
            }

            Result changed = change(user);
            if (changed.IsFailure)
            {
                return Result<OwnAccountView>.Fail(changed.Violation);
            }

            RoomGuidelines? guidelines = await rooms.FindCurrentGuidelinesAsync(cancellationToken);
            return Result<OwnAccountView>.Ok(OwnAccountView.From(user, guidelines));
        }, cancellationToken);
    }
}
