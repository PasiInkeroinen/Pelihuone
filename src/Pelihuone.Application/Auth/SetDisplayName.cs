using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Aseta näyttönimi (spec 005 kriteerit 30–32). Sääntö 24: näyttönimi tarvitaan ennen varaamista.
/// </summary>
public sealed class SetDisplayName
{
    private readonly IUserRepository _users;
    private readonly IRoomRepository _rooms;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Huoneen säännöt näkymää varten.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public SetDisplayName(IUserRepository users, IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _users = users;
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa näyttönimen.
    /// </summary>
    /// <param name="command">Näyttönimi.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Oma tili tai sääntövirhe.</returns>
    public Task<Result<OwnAccountView>> Execute(SetDisplayNameCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<OwnAccountView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(() => SetAsync(userId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<OwnAccountView>> SetAsync(Guid userId, SetDisplayNameCommand command, CancellationToken cancellationToken)
    {
        User? user = await _users.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<OwnAccountView>.Fail(new RuleViolation(RuleCodes.AuthenticationRequired, "Kirjaudu sisään."));
        }

        Result set = user.SetDisplayName(command.DisplayName);
        if (set.IsFailure)
        {
            return Result<OwnAccountView>.Fail(set.Violation);
        }

        RoomGuidelines? guidelines = await _rooms.FindCurrentGuidelinesAsync(cancellationToken);
        return Result<OwnAccountView>.Ok(OwnAccountView.From(user, guidelines));
    }
}
