namespace Pelihuone.Application.Auth;

/// <summary>
/// Käytössä olevat testikäyttäjät (spec 015, ADR 0009). Tyhjä muualla kuin kehitysympäristössä: API antaa listan vain silloin.
/// </summary>
public sealed class TestAccounts
{
    /// <summary>
    /// Luo listan.
    /// </summary>
    /// <param name="accounts">Testikäyttäjät; tyhjä lista poistaa ominaisuuden käytöstä.</param>
    public TestAccounts(IReadOnlyList<TestAccount> accounts)
    {
        All = accounts;
    }

    /// <summary>Ei testikäyttäjiä: ominaisuus ei ole käytössä.</summary>
    public static TestAccounts None { get; } = new([]);

    /// <summary>Kaikki testikäyttäjät konfiguraation järjestyksessä.</summary>
    public IReadOnlyList<TestAccount> All { get; }

    /// <summary>Onko testikirjautuminen käytössä.</summary>
    public bool Enabled => All.Count > 0;

    /// <summary>
    /// Etsii testikäyttäjän tunnuksella kirjainkoosta välittämättä.
    /// </summary>
    /// <param name="key">Tunnus.</param>
    /// <returns>Testikäyttäjä tai <c>null</c>.</returns>
    public TestAccount? Find(string key) => All.FirstOrDefault(a => string.Equals(a.Key, key.Trim(), StringComparison.OrdinalIgnoreCase));
}
