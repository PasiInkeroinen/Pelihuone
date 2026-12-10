using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Users;

/// <summary>
/// Laiteistunto: yhden laitteen kirjautuminen. Tallennetaan istuntotunnisteen tiiviste, ei tunnistetta (ADR 0003).
/// Vanheneminen lasketaan hetkestä nyt, ei taustaprosessilla (kielto 7).
/// </summary>
public sealed class DeviceSession
{
    private DeviceSession(Guid id, Guid userId, string tokenHash, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        LastUsedAt = createdAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private DeviceSession()
    {
        TokenHash = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Käyttäjän tunniste.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Istuntotunnisteen tiiviste.</summary>
    public string TokenHash { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Viimeisin käyttöhetki.</summary>
    public DateTimeOffset LastUsedAt { get; private set; }

    /// <summary>Uloskirjautumishetki tai <c>null</c>.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    /// <summary>
    /// Luo istunnon onnistuneella kirjautumisella.
    /// </summary>
    /// <param name="userId">Käyttäjä.</param>
    /// <param name="tokenHash">Istuntotunnisteen tiiviste, ei tyhjä.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Istunto tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<DeviceSession> Create(Guid userId, string tokenHash, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            return Result<DeviceSession>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Istunnolla pitää olla tunnisteen tiiviste."));
        }

        return Result<DeviceSession>.Ok(new DeviceSession(Guid.NewGuid(), userId, tokenHash, now));
    }

    /// <summary>
    /// Kertoo, onko istunto voimassa (sääntö 23): ei uloskirjautunut eikä käyttämättä vanhenemisaikaa.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="expiry">Vanhenemisaika käyttämättömänä.</param>
    /// <returns>Tosi, jos istunto on voimassa.</returns>
    public bool IsValidAt(DateTimeOffset now, TimeSpan expiry) =>
        EndedAt is null && now - LastUsedAt < expiry;

    /// <summary>
    /// Kirjaa käytön ja pitää istunnon voimassa (sääntö 23).
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="expiry">Vanhenemisaika käyttämättömänä.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>istunto-vanhentunut</c>.</returns>
    public Result Touch(DateTimeOffset now, TimeSpan expiry)
    {
        if (!IsValidAt(now, expiry))
        {
            return Result.Fail(new RuleViolation(RuleCodes.SessionExpired, "Istunto on vanhentunut. Kirjaudu uudelleen."));
        }

        LastUsedAt = now;
        return Result.Ok();
    }

    /// <summary>
    /// Päättää istunnon uloskirjautumisella.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>istunto-vanhentunut</c>, jos istunto on jo päättynyt.</returns>
    public Result End(DateTimeOffset now)
    {
        if (EndedAt is not null)
        {
            return Result.Fail(new RuleViolation(RuleCodes.SessionExpired, "Istunto on jo päättynyt."));
        }

        EndedAt = now;
        return Result.Ok();
    }
}
