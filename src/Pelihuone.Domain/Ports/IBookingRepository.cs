using Pelihuone.Domain.Bookings;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Varausten tallennus. Metodit kertovat tarpeen, eivät kyselyä (arkkitehtuuri.md, Konventiot).
/// "Voimassa" tarkoittaa tallennettua tilaa <see cref="BookingStatus.Active"/>.
/// </summary>
public interface IBookingRepository
{
    /// <summary>
    /// Hakee varauksen tunnisteella.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Varaus tai <c>null</c>.</returns>
    Task<Booking?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee pisteen voimassa olevat varaukset, jotka ovat päällekkäin välin kanssa (sääntö 14).
    /// </summary>
    /// <param name="stationCode">Pelipisteen tunnus.</param>
    /// <param name="slot">Aikaväli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Päällekkäiset varaukset.</returns>
    Task<IReadOnlyList<Booking>> FindActiveForStationAsync(string stationCode, TimeSlot slot, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee voimassa olevat yhteistä TV:tä käyttävät varaukset, jotka ovat päällekkäin välin kanssa (sääntö 17).
    /// </summary>
    /// <param name="slot">Aikaväli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Päällekkäiset TV-varaukset.</returns>
    Task<IReadOnlyList<Booking>> FindActiveUsingSharedTvAsync(TimeSlot slot, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee kaikki voimassa olevat varaukset, jotka osuvat väliin [<paramref name="from"/>, <paramref name="to"/>)
    /// (sääntö 18, saatavuus).
    /// </summary>
    /// <param name="from">Alku.</param>
    /// <param name="to">Loppu, ei kuulu väliin.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Varaukset alkuhetken mukaan järjestettynä.</returns>
    Task<IReadOnlyList<Booking>> FindActiveOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee käyttäjän voimassa olevat varaukset, jotka osuvat väliin [<paramref name="from"/>, <paramref name="to"/>)
    /// (sääntö 16: päivän käytetty aika; sääntö 19: eston ajan varaukset).
    /// </summary>
    /// <param name="userId">Käyttäjä.</param>
    /// <param name="from">Alku.</param>
    /// <param name="to">Loppu, ei kuulu väliin.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Varaukset alkuhetken mukaan järjestettynä.</returns>
    Task<IReadOnlyList<Booking>> FindActiveForUserAsync(Guid userId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee perutut varaukset, joiden väli osui väliin [<paramref name="from"/>, <paramref name="to"/>) (sääntö 29: perutut syittäin).
    /// </summary>
    /// <param name="from">Alku.</param>
    /// <param name="to">Loppu, ei kuulu väliin.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Perutut varaukset.</returns>
    Task<IReadOnlyList<Booking>> FindCancelledOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää uuden varauksen. Tallentuu, kun yksikkö päätetään (<see cref="IUnitOfWork.CommitAsync(CancellationToken)"/>).
    /// </summary>
    /// <param name="booking">Varaus.</param>
    void Add(Booking booking);
}
