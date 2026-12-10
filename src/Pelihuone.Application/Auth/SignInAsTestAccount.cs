using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Kirjaa testikäyttäjänä sisään ilman koodia (spec 015 kriteerit 2–8, ADR 0009). Toimii vain, kun testikäyttäjät ovat käytössä,
/// eli kehitysympäristössä. Ensimmäinen kirjautuminen luo käyttäjän näyttönimen ja voimassa olevien sääntöjen hyväksynnän kanssa;
/// muuten testikäyttäjä on tavallinen käyttäjä, ja säännöt koskevat sitä.
/// </summary>
public sealed class SignInAsTestAccount
{
    private readonly TestAccounts _accounts;
    private readonly IUserRepository _users;
    private readonly IRoomRepository _rooms;
    private readonly ISessionRepository _sessions;
    private readonly ICodeHasher _hasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="accounts">Käytössä olevat testikäyttäjät.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Pelihuone ja sen säännöt.</param>
    /// <param name="sessions">Laiteistunnot.</param>
    /// <param name="hasher">Istuntotunnisteen luonti ja tiiviste.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    public SignInAsTestAccount(TestAccounts accounts, IUserRepository users, IRoomRepository rooms, ISessionRepository sessions, ICodeHasher hasher, IUnitOfWork unitOfWork, IClock clock)
    {
        _accounts = accounts;
        _users = users;
        _rooms = rooms;
        _sessions = sessions;
        _hasher = hasher;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// Kirjaa testikäyttäjänä sisään.
    /// </summary>
    /// <param name="command">Testikäyttäjän tunnus.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Istunto ja käyttäjä, tai <c>ei-loydy</c>, kun tunnusta ei ole tai ominaisuus ei ole käytössä.</returns>
    public Task<Result<LoggedIn>> Execute(SignInAsTestAccountCommand command, CancellationToken cancellationToken)
    {
        // Ei käytössä ja tuntematon tunnus näyttävät samalta: reittiä ei ole (kriteerit 6 ja 7).
        TestAccount? account = _accounts.Find(command.Key ?? string.Empty);
        if (account is null)
        {
            return Task.FromResult(Result<LoggedIn>.Fail(Permissions.NotFound("Testikäyttäjää ei ole.")));
        }

        Result<Email> email = account.Email();
        if (email.IsFailure)
        {
            return Task.FromResult(Result<LoggedIn>.Fail(email.Violation));
        }

        return _unitOfWork.RunAsync(() => SignInAsync(account, email.Value, cancellationToken), cancellationToken);
    }

    private async Task<Result<LoggedIn>> SignInAsync(TestAccount account, Email email, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.Now();
        User? user = await _users.FindByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            Result<User> created = User.Create(email, account.Role, now);
            if (created.IsFailure)
            {
                return Result<LoggedIn>.Fail(created.Violation);
            }

            user = created.Value;
            Result named = user.SetDisplayName(account.DisplayName);
            if (named.IsFailure)
            {
                return Result<LoggedIn>.Fail(named.Violation);
            }

            // Testikäyttäjä voi varata heti (kriteeri 3). Myöhemmin julkaistu versio hyväksytään aloitusnäkymässä kuten muillakin (sääntö 24).
            RoomGuidelines? guidelines = await _rooms.FindCurrentGuidelinesAsync(cancellationToken);
            if (guidelines is not null)
            {
                user.AcceptGuidelines(guidelines.Version);
            }

            _users.Add(user);
        }
        else
        {
            // Konfiguraatio määrää testikäyttäjän roolin, vaikka admin olisi vaihtanut sen (kriteeri 8).
            Result assigned = user.AssignRole(account.Role);
            if (assigned.IsFailure)
            {
                return Result<LoggedIn>.Fail(assigned.Violation);
            }
        }

        string token = _hasher.NewSessionToken();
        _sessions.Add(DeviceSession.Create(user.Id, _hasher.Hash(token), now).Value);
        return Result<LoggedIn>.Ok(new LoggedIn(token, user.Id, user.Role, user.DisplayName));
    }
}
