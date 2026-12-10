using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Tunnista laiteistunto (spec 005; spec 001 kriteerit 41 ja 43). Toteuttaa säännön 23: istunto on voimassa, kunnes se päätetään
/// tai se vanhenee käyttämättömänä; vanheneminen lasketaan hetkestä nyt (kielto 7). Käyttö kirjataan, jotta istunto pysyy voimassa.
/// </summary>
public sealed class AuthenticateSession
{
    private readonly ISessionRepository _sessions;
    private readonly IUserRepository _users;
    private readonly ICodeHasher _hasher;
    private readonly ISystemSettings _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="sessions">Laiteistunnot.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="hasher">Tiivistäjä.</param>
    /// <param name="settings">Istunnon vanhenemisaika.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    public AuthenticateSession(ISessionRepository sessions, IUserRepository users, ICodeHasher hasher, ISystemSettings settings, IUnitOfWork unitOfWork, IClock clock)
    {
        _sessions = sessions;
        _users = users;
        _hasher = hasher;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// Tunnistaa istunnon ja kirjaa sen käytön.
    /// </summary>
    /// <param name="command">Istuntotunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tekijä tai sääntövirhe <c>istunto-vanhentunut</c>.</returns>
    public Task<Result<AuthenticatedUser>> Execute(AuthenticateSessionCommand command, CancellationToken cancellationToken) =>
        _unitOfWork.RunAsync(() => AuthenticateAsync(command, cancellationToken), cancellationToken);

    private async Task<Result<AuthenticatedUser>> AuthenticateAsync(AuthenticateSessionCommand command, CancellationToken cancellationToken)
    {
        DeviceSession? session = string.IsNullOrWhiteSpace(command.Token)
            ? null
            : await _sessions.FindByTokenHashAsync(_hasher.Hash(command.Token), cancellationToken);
        if (session is null)
        {
            return Expired();
        }

        Result touched = session.Touch(_clock.Now(), _settings.SessionExpiry);
        if (touched.IsFailure)
        {
            return Result<AuthenticatedUser>.Fail(touched.Violation);
        }

        User? user = await _users.FindByIdAsync(session.UserId, cancellationToken);
        return user is null ? Expired() : Result<AuthenticatedUser>.Ok(new AuthenticatedUser(user.Id, user.Role));
    }

    private static Result<AuthenticatedUser> Expired() =>
        Result<AuthenticatedUser>.Fail(new RuleViolation(RuleCodes.SessionExpired, "Istunto on vanhentunut. Kirjaudu uudelleen."));
}
