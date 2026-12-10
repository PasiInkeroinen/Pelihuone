using System.Text.RegularExpressions;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Tietosuojatarkistus (spec 001 kriteeri 50, kielto 8): vastauksessa ei ole sähköpostia, 6-numeroista koodia eikä tiivistettä.
/// </summary>
public static partial class Privacy
{
    /// <summary>
    /// Varmistaa, ettei vastauksen runko paljasta sähköpostia, koodia tai tiivistettä.
    /// </summary>
    /// <param name="body">Vastauksen runko.</param>
    public static void AssertClean(string body)
    {
        // Kirjautumisvastauksen istuntotunniste on käyttäjän oma tunniste, ei koodi eikä tiiviste (spec 005 kriteeri 41).
        body = SessionField().Replace(body, "\"istunto\":\"***\"");

        Assert.False(EmailPattern().IsMatch(body), $"Vastauksessa on sähköpostiosoite: {body}");
        Assert.False(CodePattern().IsMatch(body), $"Vastauksessa on 6-numeroinen koodi: {body}");
        Assert.False(HashPattern().IsMatch(body), $"Vastauksessa on tiiviste: {body}");
    }

    [GeneratedRegex(@"[^@\s""]+@[^@\s""]+\.[^@\s""]+")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"""istunto"":""[^""]*""")]
    private static partial Regex SessionField();

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodePattern();

    // Sha256CodeHasher tuottaa 64 heksamerkkiä.
    [GeneratedRegex(@"[A-Fa-f0-9]{64}")]
    private static partial Regex HashPattern();
}
