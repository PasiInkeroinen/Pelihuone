namespace Pelihuone.Domain.Shared;

/// <summary>
/// Säännön hylkäys: tunnus, viesti asiakkaan sanoin ja yksityiskohdat.
/// Sääntövirhe on paluuarvo, ei poikkeus (rajapinta.md, Virheet).
/// </summary>
public sealed record RuleViolation
{
    /// <summary>
    /// Luo sääntövirheen.
    /// </summary>
    /// <param name="code">Kebab-case-tunnus, esim. <c>paallekkainen-varaus</c> (<see cref="RuleCodes"/>).</param>
    /// <param name="message">Viesti asiakkaan sanoin suomeksi.</param>
    /// <param name="details">Yksityiskohdat sanakirjana; tyhjä, jos niitä ei ole.</param>
    public RuleViolation(string code, string message, IReadOnlyDictionary<string, string>? details = null)
    {
        Code = code;
        Message = message;
        Details = details ?? new Dictionary<string, string>();
    }

    /// <summary>Kebab-case-tunnus, jonka API palauttaa kentässä <c>syy</c>.</summary>
    public string Code { get; }

    /// <summary>Viesti asiakkaan sanoin, jonka API palauttaa kentässä <c>viesti</c>.</summary>
    public string Message { get; }

    /// <summary>Yksityiskohdat, jotka API palauttaa kentässä <c>tiedot</c>.</summary>
    public IReadOnlyDictionary<string, string> Details { get; }
}
