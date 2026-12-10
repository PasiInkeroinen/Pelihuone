using Pelihuone.Domain.Events;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Tapahtumien tallennus.
/// </summary>
public interface IRoomEventRepository
{
    /// <summary>
    /// Hakee tapahtuman tunnisteella.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tapahtuma tai <c>null</c>.</returns>
    Task<RoomEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee voimassa olevat tapahtumat, jotka osuvat väliin [<paramref name="from"/>, <paramref name="to"/>)
    /// (säännöt 15 ja 18, saatavuus).
    /// </summary>
    /// <param name="from">Alku.</param>
    /// <param name="to">Loppu, ei kuulu väliin.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Päällekkäiset tapahtumat alkuhetken mukaan järjestettynä.</returns>
    Task<IReadOnlyList<RoomEvent>> FindActiveOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee voimassa olevat tapahtumat, jotka päättyvät hetken <paramref name="from"/> jälkeen, sivu kerrallaan.
    /// </summary>
    /// <param name="from">Hetki, jonka jälkeen päättyvät tulevat mukaan.</param>
    /// <param name="skip">Ohitettavien määrä.</param>
    /// <param name="take">Palautettavien enimmäismäärä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tapahtumat alkuhetken mukaan ja niiden kokonaismäärä.</returns>
    Task<(IReadOnlyList<RoomEvent> Items, int Total)> ListActiveFromAsync(DateTimeOffset from, int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää tapahtuman.
    /// </summary>
    /// <param name="roomEvent">Tapahtuma.</param>
    void Add(RoomEvent roomEvent);
}
