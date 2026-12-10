using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Käyttäjien tallennus.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Hakee käyttäjän tunnisteella.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käyttäjä tai <c>null</c>.</returns>
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee käyttäjän sähköpostiosoitteella kirjautumista varten (sääntö 22).
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käyttäjä tai <c>null</c>.</returns>
    Task<User?> FindByEmailAsync(Email email, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee käyttäjien näyttönimet saatavuusnäkymää varten (sääntö 25).
    /// </summary>
    /// <param name="ids">Tunnisteet.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Näyttönimet tunnisteittain; puuttuva nimi on <c>null</c>.</returns>
    Task<IReadOnlyDictionary<Guid, string?>> FindDisplayNamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee käyttäjät, joiden näyttönimessä on annettu teksti kirjainkoosta välittämättä, näyttönimen mukaan sivu kerrallaan (spec 014).
    /// </summary>
    /// <param name="text">Haettava teksti.</param>
    /// <param name="skip">Ohitettavien määrä.</param>
    /// <param name="take">Enimmäismäärä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käyttäjät ja kokonaismäärä.</returns>
    Task<(IReadOnlyList<User> Items, int Total)> SearchByDisplayNameAsync(string text, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee kaikki käyttäjät, joilla on annettu rooli (vikailmoitus adminille, spec 011).
    /// </summary>
    /// <param name="role">Rooli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käyttäjät.</returns>
    Task<IReadOnlyList<User>> FindByRoleAsync(Role role, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee kaikki käyttäjät (tapahtumailmoitukset, spec 011).
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käyttäjät.</returns>
    Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Hakee käyttäjät tunnisteilla (ilmoitusten vastaanottajat, sääntö 28).
    /// </summary>
    /// <param name="ids">Tunnisteet.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Löytyneet käyttäjät.</returns>
    Task<IReadOnlyList<User>> FindByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää käyttäjän.
    /// </summary>
    /// <param name="user">Käyttäjä.</param>
    void Add(User user);
}
