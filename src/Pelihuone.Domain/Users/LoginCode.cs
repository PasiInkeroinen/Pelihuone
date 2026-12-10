using Pelihuone.Domain.Shared;
using System.Security.Cryptography;
using System.Text;

namespace Pelihuone.Domain.Users;

/// <summary>
/// Kirjautumiskoodi: lyhytikäinen ja kertakäyttöinen, tallennetaan vain tiivisteenä (sääntö 22, kielto 8, ADR 0003).
/// Liian monen väärän yrityksen jälkeen koodi mitätöityy.
/// </summary>
public sealed class LoginCode
{
    private LoginCode(Guid id, Email email, string codeHash, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        Id = id;
        Email = email;
        CodeHash = codeHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private LoginCode()
    {
        Email = null!;
        CodeHash = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Osoite, johon koodi lähetettiin.</summary>
    public Email Email { get; private set; }

    /// <summary>Koodin tiiviste. Koodia itseään ei tallenneta.</summary>
    public string CodeHash { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Hetki, jonka jälkeen koodi ei kelpaa.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Käyttöhetki tai <c>null</c>.</summary>
    public DateTimeOffset? UsedAt { get; private set; }

    /// <summary>Väärien yritysten määrä.</summary>
    public int FailedAttempts { get; private set; }

    /// <summary>Mitätöintihetki liian monen väärän yrityksen jälkeen tai <c>null</c>.</summary>
    public DateTimeOffset? InvalidatedAt { get; private set; }

    /// <summary>
    /// Luo koodin.
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <param name="codeHash">Koodin tiiviste, ei tyhjä.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="validity">Voimassaoloaika (asetus, kielto 9).</param>
    /// <returns>Koodi tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<LoginCode> Create(Email email, string codeHash, DateTimeOffset now, TimeSpan validity)
    {
        if (string.IsNullOrWhiteSpace(codeHash) || validity <= TimeSpan.Zero)
        {
            return Result<LoginCode>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Koodilla pitää olla tiiviste ja voimassaoloaika."));
        }

        return Result<LoginCode>.Ok(new LoginCode(Guid.NewGuid(), email, codeHash, now, now + validity));
    }

    /// <summary>
    /// Kertoo, voiko koodilla vielä kirjautua: ei käytetty, ei mitätöity eikä vanhentunut.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Tosi, jos koodi kelpaa.</returns>
    public bool IsUsableAt(DateTimeOffset now) => UsedAt is null && InvalidatedAt is null && now < ExpiresAt;

    /// <summary>
    /// Lunastaa koodin. Toteuttaa säännön 22: kertakäyttöinen, voimassa rajatun ajan; väärä yritys lasketaan,
    /// ja <paramref name="maxAttempts"/>. väärä yritys mitätöi koodin.
    /// </summary>
    /// <param name="candidateHash">Annetun koodin tiiviste.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="maxAttempts">Väärien yritysten enimmäismäärä (asetus).</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>koodi-virheellinen</c>.</returns>
    public Result Redeem(string candidateHash, DateTimeOffset now, int maxAttempts)
    {
        if (!IsUsableAt(now))
        {
            return Invalid();
        }

        // Vertailu vakioajassa, jotta tiivisteen alkua ei voi arvata vastausajasta.
        bool matches = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidateHash), Encoding.UTF8.GetBytes(CodeHash));
        if (!matches)
        {
            FailedAttempts++;
            if (FailedAttempts >= maxAttempts)
            {
                InvalidatedAt = now;
            }

            return Invalid();
        }

        UsedAt = now;
        return Result.Ok();
    }

    /// <summary>
    /// Mitätöi koodin, koska samaan osoitteeseen pyydettiin uusi (sääntö 22: vain uusin koodi kelpaa).
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen; jo kelpaamaton koodi pysyy ennallaan.</returns>
    public Result Supersede(DateTimeOffset now)
    {
        if (IsUsableAt(now))
        {
            InvalidatedAt = now;
        }

        return Result.Ok();
    }

    private static Result Invalid() =>
        Result.Fail(new RuleViolation(RuleCodes.InvalidCode, "Koodi on väärä tai vanhentunut. Pyydä uusi koodi."));
}
