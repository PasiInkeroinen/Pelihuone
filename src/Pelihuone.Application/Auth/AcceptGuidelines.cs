using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Hyväksy huoneen säännöt (spec 005 kriteerit 33–36). Sääntö 24: voimassa olevan version hyväksyntä ennen varaamista.
/// </summary>
public sealed class AcceptGuidelines
{
    private readonly IUserRepository _users;
    private readonly IRoomRepository _rooms;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Huoneen säännöt.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public AcceptGuidelines(IUserRepository users, IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _users = users;
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Kirjaa voimassa olevan version hyväksytyksi.
    /// </summary>
    /// <param name="command">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Oma tili tai sääntövirhe <c>ei-loydy</c>, jos sääntöjä ei ole julkaistu.</returns>
    public Task<Result<OwnAccountView>> Execute(AcceptGuidelinesCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<OwnAccountView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(() => AcceptAsync(userId.Value, cancellationToken), cancellationToken);
    }

    private async Task<Result<OwnAccountView>> AcceptAsync(Guid userId, CancellationToken cancellationToken)
    {
        User? user = await _users.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<OwnAccountView>.Fail(new RuleViolation(RuleCodes.AuthenticationRequired, "Kirjaudu sisään."));
        }

        RoomGuidelines? guidelines = await _rooms.FindCurrentGuidelinesAsync(cancellationToken);
        if (guidelines is null)
        {
            return Result<OwnAccountView>.Fail(Permissions.NotFound("Pelihuoneen sääntöjä ei ole vielä julkaistu."));
        }

        Result accepted = user.AcceptGuidelines(guidelines.Version);
        return accepted.IsFailure
            ? Result<OwnAccountView>.Fail(accepted.Violation)
            : Result<OwnAccountView>.Ok(OwnAccountView.From(user, guidelines));
    }
}
