using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Users;

/// <summary>
/// Sähköpostiosoite: kirjautumisen tunniste. Ei näy missään vastauksessa eikä lokissa (kielto 8).
/// </summary>
public sealed record Email
{
    private Email(string value)
    {
        Value = value;
    }

    /// <summary>Osoite pienillä kirjaimilla.</summary>
    public string Value { get; }

    /// <summary>Osoitteen domain, esim. <c>edu.xamk.fi</c> (sääntö 22).</summary>
    public string Domain => Value[(Value.IndexOf('@') + 1)..];

    /// <summary>
    /// Luo sähköpostiosoitteen. Osoitteessa on yksi <c>@</c>, sen molemmin puolin tekstiä ja domainissa piste.
    /// </summary>
    /// <param name="value">Osoite.</param>
    /// <returns>Osoite tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<Email> Create(string value)
    {
        string trimmed = (value ?? string.Empty).Trim().ToLowerInvariant();
        int at = trimmed.IndexOf('@');
        bool valid = trimmed.Length <= 254
            && at > 0
            && at == trimmed.LastIndexOf('@')
            && trimmed.IndexOf('.', at) > at + 1
            && !trimmed.EndsWith('.')
            && !trimmed.Any(char.IsWhiteSpace);
        if (!valid)
        {
            // Viestiin ei laiteta osoitetta (kielto 8).
            return Result<Email>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Sähköpostiosoite ei kelpaa."));
        }

        return Result<Email>.Ok(new Email(trimmed));
    }

    /// <summary>
    /// Piilottaa osoitteen, jotta se ei päädy lokiin tai virheviestiin vahingossa (kielto 8).
    /// </summary>
    /// <returns>Teksti ilman osoitetta.</returns>
    public override string ToString() => "Email(***)";
}
