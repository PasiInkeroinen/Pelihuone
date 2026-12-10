using Pelihuone.Application.Auth;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Anna rooli (spec 008 kriteerit 12–15). Toteuttaa säännöt 20 ja 23: vain admin antaa roolin; rooli tulee voimaan seuraavassa pyynnössä.
/// </summary>
public sealed class AssignRole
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
    public AssignRole(IUserRepository users, IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _users = users;
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Antaa roolin.
    /// </summary>
    /// <param name="command">Käyttäjä ja rooli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käyttäjän tili tai sääntövirhe.</returns>
    public Task<Result<OwnAccountView>> Execute(AssignRoleCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<OwnAccountView>.Fail(adminId.Violation));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            User? user = await _users.FindByIdAsync(command.UserId, cancellationToken);
            if (user is null)
            {
                return Result<OwnAccountView>.Fail(Permissions.NotFound("Käyttäjää ei ole."));
            }

            Result assigned = user.AssignRole(command.Role);
            return assigned.IsFailure
                ? Result<OwnAccountView>.Fail(assigned.Violation)
                : Result<OwnAccountView>.Ok(OwnAccountView.From(user, await _rooms.FindCurrentGuidelinesAsync(cancellationToken)));
        }, cancellationToken);
    }
}
