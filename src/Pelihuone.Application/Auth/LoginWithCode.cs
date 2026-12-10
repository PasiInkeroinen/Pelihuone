using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Kirjaudu koodilla (spec 005 kriteerit 12–21). Toteuttaa säännöt 22 (vain uusin koodi, kertakäyttöinen, yritysraja) ja 23 (uusi laiteistunto).
/// Uusi osoite saa käyttäjän roolilla opiskelija; ensimmäiset adminit on luotu konfiguraatiosta.
/// </summary>
public sealed class LoginWithCode
{
    private readonly ILoginCodeRepository _loginCodes;
    private readonly IUserRepository _users;
    private readonly ISessionRepository _sessions;
    private readonly ICodeHasher _hasher;
    private readonly ISystemSettings _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="loginCodes">Kirjautumiskoodit.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="sessions">Laiteistunnot.</param>
    /// <param name="hasher">Tiivistäjä.</param>
    /// <param name="settings">Yritysraja.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    public LoginWithCode(ILoginCodeRepository loginCodes, IUserRepository users, ISessionRepository sessions, ICodeHasher hasher, ISystemSettings settings, IUnitOfWork unitOfWork, IClock clock)
    {
        _loginCodes = loginCodes;
        _users = users;
        _sessions = sessions;
        _hasher = hasher;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// Lunastaa koodin ja luo laiteistunnon.
    /// </summary>
    /// <param name="command">Osoite ja koodi.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Istunto ja käyttäjä tai sääntövirhe <c>koodi-virheellinen</c>.</returns>
    public Task<Result<LoggedIn>> Execute(LoginWithCodeCommand command, CancellationToken cancellationToken)
    {
        Result<Email> email = Email.Create(command.Email);
        if (email.IsFailure)
        {
            return Task.FromResult(Invalid());
        }

        // Väärä yritys tallennetaan, jotta yritysraja toimii (commitOnFailure).
        return _unitOfWork.RunAsync(() => LoginAsync(email.Value, command.Code, cancellationToken), cancellationToken, commitOnFailure: true);
    }

    private async Task<Result<LoggedIn>> LoginAsync(Email email, string code, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.Now();
        IReadOnlyList<LoginCode> usable = await _loginCodes.FindUsableForEmailAsync(email, now, cancellationToken);
        LoginCode? loginCode = usable.OrderByDescending(c => c.CreatedAt).FirstOrDefault();
        if (loginCode is null)
        {
            return Invalid();
        }

        Result redeemed = loginCode.Redeem(_hasher.Hash(LoginCodeHash.Input(email, code)), now, _settings.LoginCodeMaxAttempts);
        if (redeemed.IsFailure)
        {
            return Result<LoggedIn>.Fail(redeemed.Violation);
        }

        User? user = await _users.FindByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            user = User.Create(email, Role.Student, now).Value;
            _users.Add(user);
        }

        string token = _hasher.NewSessionToken();
        _sessions.Add(DeviceSession.Create(user.Id, _hasher.Hash(token), now).Value);
        return Result<LoggedIn>.Ok(new LoggedIn(token, user.Id, user.Role, user.DisplayName));
    }

    private static Result<LoggedIn> Invalid() =>
        Result<LoggedIn>.Fail(new RuleViolation(RuleCodes.InvalidCode, "Koodi on väärä tai vanhentunut. Pyydä uusi koodi."));
}
