using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Kirjautumiskoodien tallennus. Koodista tallennetaan vain tiiviste (kielto 8).
/// </summary>
public interface ILoginCodeRepository
{
    /// <summary>
    /// Hakee osoitteen koodit, joita ei ole käytetty eikä mitätöity ja jotka ovat voimassa hetkellä <paramref name="now"/>.
    /// Koska uusi koodi mitätöi edelliset, niitä on enintään yksi (spec 005 kriteeri 11).
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Kelpaavat koodit.</returns>
    Task<IReadOnlyList<LoginCode>> FindUsableForEmailAsync(Email email, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee osoitteelle hetken <paramref name="since"/> jälkeen luodut koodit pyyntörajaa varten (sääntö 22).
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <param name="since">Hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Koodit luontihetken mukaan järjestettynä.</returns>
    Task<IReadOnlyList<LoginCode>> FindCreatedSinceAsync(Email email, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää koodin.
    /// </summary>
    /// <param name="loginCode">Koodi.</param>
    void Add(LoginCode loginCode);
}
