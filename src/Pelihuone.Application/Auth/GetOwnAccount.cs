using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Lue oma tili (spec 005 kriteerit 22 ja 29).
/// </summary>
public sealed class GetOwnAccount
{
    private readonly IUserRepository _users;
    private readonly IRoomRepository _rooms;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Huoneen säännöt.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public GetOwnAccount(IUserRepository users, IRoomRepository rooms, ICurrentUser currentUser)
    {
        _users = users;
        _rooms = rooms;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lukee oman tilin.
    /// </summary>
    /// <param name="query">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Oma tili tai sääntövirhe <c>kirjautuminen-puuttuu</c>.</returns>
    public async Task<Result<OwnAccountView>> Execute(GetOwnAccountQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Result<OwnAccountView>.Fail(userId.Violation);
        }

        User? user = await _users.FindByIdAsync(userId.Value, cancellationToken);
        if (user is null)
        {
            return Result<OwnAccountView>.Fail(new RuleViolation(RuleCodes.AuthenticationRequired, "Kirjaudu sisään."));
        }

        RoomGuidelines? guidelines = await _rooms.FindCurrentGuidelinesAsync(cancellationToken);
        return Result<OwnAccountView>.Ok(OwnAccountView.From(user, guidelines));
    }
}
