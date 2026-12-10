using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Rooms;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Pelihuoneen, sen pelipisteiden ja huoneen sääntöjen tallennus.
/// </summary>
public interface IRoomRepository
{
    /// <summary>
    /// Hakee pelihuoneen. Tässä versiossa niitä on yksi (arkkitehtuuri.md, Ei-tavoitteet).
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pelihuone.</returns>
    Task<GameRoom> GetRoomAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Hakee pelipisteen tunnuksella.
    /// </summary>
    /// <param name="code">Tunnus, esim. <c>PC-4</c>.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pelipiste tai <c>null</c>.</returns>
    Task<GamingStation?> FindStationAsync(string code, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee kaikki pelipisteet, myös huollossa olevat; poistetut eivät tule mukaan.
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pelipisteet tunnuksen mukaan järjestettynä.</returns>
    Task<IReadOnlyList<GamingStation>> ListStationsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lisää pelipisteen.
    /// </summary>
    /// <param name="station">Pelipiste.</param>
    void AddStation(GamingStation station);

    /// <summary>
    /// Hakee voimassa olevat huoneen säännöt (sääntö 24).
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Uusin versio tai <c>null</c>, jos sääntöjä ei ole julkaistu.</returns>
    Task<RoomGuidelines?> FindCurrentGuidelinesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lisää uuden version huoneen säännöistä.
    /// </summary>
    /// <param name="guidelines">Säännöt.</param>
    void AddGuidelines(RoomGuidelines guidelines);
}
