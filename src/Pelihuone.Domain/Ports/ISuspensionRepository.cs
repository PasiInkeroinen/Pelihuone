using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Estojen tallennus.
/// </summary>
public interface ISuspensionRepository
{
    /// <summary>
    /// Hakee eston tunnisteella.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Esto tai <c>null</c>.</returns>
    Task<Suspension?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee käyttäjän poistamattomat estot, jotka päättyvät hetken <paramref name="now"/> jälkeen (sääntö 19).
    /// </summary>
    /// <param name="userId">Käyttäjä.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Voimassa olevat ja tulevat estot.</returns>
    Task<IReadOnlyList<Suspension>> FindCurrentForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee kaikkien käyttäjien poistamattomat estot, jotka päättyvät hetken <paramref name="now"/> jälkeen, alun mukaan (spec 014).
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Voimassa olevat ja tulevat estot.</returns>
    Task<IReadOnlyList<Suspension>> FindCurrentAsync(DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää eston.
    /// </summary>
    /// <param name="suspension">Esto.</param>
    void Add(Suspension suspension);
}
