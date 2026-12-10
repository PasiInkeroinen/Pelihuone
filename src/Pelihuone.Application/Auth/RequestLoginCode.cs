using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyydä kirjautumiskoodi (spec 005 kriteerit 1–11). Toteuttaa säännön 22: vain sallitun domainin osoitteeseen,
/// pyyntöraja aikaikkunassa, koodista tallennetaan vain tiiviste. Kirjautumiskoodi lähetetään heti tästä use casesta; muut ilmoitukset kulkevat jonon kautta (kielto 12, ADR 0007).
/// </summary>
public sealed class RequestLoginCode
{
    private readonly ILoginCodeRepository _loginCodes;
    private readonly ICodeHasher _hasher;
    private readonly IEmailSender _emailSender;
    private readonly ISystemSettings _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="loginCodes">Kirjautumiskoodit.</param>
    /// <param name="hasher">Tiivistäjä ja koodin arpoja.</param>
    /// <param name="emailSender">Sähköpostin lähetys.</param>
    /// <param name="settings">Sallitut domainit, voimassaolo ja pyyntöraja.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    public RequestLoginCode(ILoginCodeRepository loginCodes, ICodeHasher hasher, IEmailSender emailSender, ISystemSettings settings, IUnitOfWork unitOfWork, IClock clock)
    {
        _loginCodes = loginCodes;
        _hasher = hasher;
        _emailSender = emailSender;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// Luo koodin ja lähettää sen osoitteeseen.
    /// </summary>
    /// <param name="command">Osoite.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Lähetetty tai sääntövirhe <c>virheellinen-arvo</c>, <c>domain-ei-sallittu</c> tai <c>liian-monta-pyyntoa</c>.</returns>
    public async Task<Result<LoginCodeRequested>> Execute(RequestLoginCodeCommand command, CancellationToken cancellationToken)
    {
        Result<Email> email = Email.Create(command.Email);
        if (email.IsFailure)
        {
            return Result<LoginCodeRequested>.Fail(email.Violation);
        }

        if (!_settings.AllowedDomains.Contains(email.Value.Domain, StringComparer.OrdinalIgnoreCase))
        {
            return Result<LoginCodeRequested>.Fail(new RuleViolation(
                RuleCodes.DomainNotAllowed,
                "Kirjautuminen onnistuu vain Xamkin sähköpostiosoitteella.",
                new Dictionary<string, string> { ["domain"] = email.Value.Domain }));
        }

        string code = _hasher.NewLoginCode();
        Result<LoginCodeRequested> created = await _unitOfWork.RunAsync(() => CreateAsync(email.Value, code, cancellationToken), cancellationToken);

        // Lähetys vasta tallennuksen jälkeen: koodi, jota ei ole tallennettu, ei saa lähteä.
        if (created.IsSuccess)
        {
            await _emailSender.SendLoginCodeAsync(email.Value, code, _settings.LoginCodeValidity, cancellationToken);
        }

        return created;
    }

    private async Task<Result<LoginCodeRequested>> CreateAsync(Email email, string code, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.Now();
        IReadOnlyList<LoginCode> recent = await _loginCodes.FindCreatedSinceAsync(email, now - _settings.LoginCodeRequestWindow, cancellationToken);
        if (recent.Count >= _settings.LoginCodeRequestLimit)
        {
            // Uusi pyyntö onnistuu, kun ikkunan vanhin koodi putoaa ikkunasta.
            TimeSpan wait = recent.Min(c => c.CreatedAt) + _settings.LoginCodeRequestWindow - now;
            return Result<LoginCodeRequested>.Fail(new RuleViolation(
                RuleCodes.TooManyRequests,
                "Koodia on pyydetty liian monta kertaa. Yritä hetken päästä uudelleen.",
                new Dictionary<string, string> { ["sekunnit"] = ((int)Math.Ceiling(wait.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture) }));
        }

        Result<LoginCode> loginCode = LoginCode.Create(email, _hasher.Hash(LoginCodeHash.Input(email, code)), now, _settings.LoginCodeValidity);
        if (loginCode.IsFailure)
        {
            return Result<LoginCodeRequested>.Fail(loginCode.Violation);
        }

        // Sääntö 22: vain uusin koodi kelpaa, joten aiemmat mitätöidään samassa yksikössä.
        foreach (LoginCode previous in await _loginCodes.FindUsableForEmailAsync(email, now, cancellationToken))
        {
            previous.Supersede(now);
        }

        _loginCodes.Add(loginCode.Value);
        return Result<LoginCodeRequested>.Ok(new LoginCodeRequested(_settings.LoginCodeValidity));
    }
}
