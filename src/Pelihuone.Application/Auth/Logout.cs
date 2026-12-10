using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Kirjaudu ulos (spec 005 kriteerit 26 ja 27). Toteuttaa säännön 23: päättää vain tämän laitteen istunnon.
/// </summary>
public sealed class Logout
{
    private readonly ISessionRepository _sessions;
    private readonly ICodeHasher _hasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="sessions">Laiteistunnot.</param>
    /// <param name="hasher">Tiivistäjä.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public Logout(ISessionRepository sessions, ICodeHasher hasher, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _sessions = sessions;
        _hasher = hasher;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Päättää istunnon.
    /// </summary>
    /// <param name="command">Istuntotunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Päätetyn istunnon tunniste tai sääntövirhe.</returns>
    public Task<Result<Guid>> Execute(LogoutCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(userId);
        }

        return _unitOfWork.RunAsync(() => EndAsync(userId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<Guid>> EndAsync(Guid userId, LogoutCommand command, CancellationToken cancellationToken)
    {
        DeviceSession? session = await _sessions.FindByTokenHashAsync(_hasher.Hash(command.Token), cancellationToken);

        // Toisen käyttäjän istuntoa ei voi päättää, vaikka tunniste olisi tiedossa.
        if (session is null || session.UserId != userId)
        {
            return Result<Guid>.Fail(new RuleViolation(RuleCodes.SessionExpired, "Istunto on vanhentunut. Kirjaudu uudelleen."));
        }

        Result ended = session.End(_clock.Now());
        return ended.IsFailure ? Result<Guid>.Fail(ended.Violation) : Result<Guid>.Ok(session.Id);
    }
}
