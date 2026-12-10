using Pelihuone.Domain.Catalog;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Sisällön tallennus: pelit, pelitoiveet, vikailmoitukset, tiedotteet (spec 009) ja kuvat (spec 013). Huoneen säännöt ovat <see cref="IRoomRepository"/>-portissa.
/// </summary>
public interface ICatalogRepository
{
    /// <summary>
    /// Hakee pelit nimen mukaan.
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pelit.</returns>
    Task<IReadOnlyList<Game>> ListGamesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lisää pelin.
    /// </summary>
    /// <param name="game">Peli.</param>
    void AddGame(Game game);

    /// <summary>
    /// Hakee pelin asennuksineen.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Peli tai <c>null</c>.</returns>
    Task<Game?> FindGameAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Poistaa pelin asennuksineen.
    /// </summary>
    /// <param name="game">Peli.</param>
    void RemoveGame(Game game);

    /// <summary>
    /// Hakee pelitoiveet uusin ensin, sivu kerrallaan.
    /// </summary>
    /// <param name="skip">Ohitettavien määrä.</param>
    /// <param name="take">Enimmäismäärä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Toiveet ja kokonaismäärä.</returns>
    Task<(IReadOnlyList<GameRequest> Items, int Total)> ListGameRequestsAsync(int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää pelitoiveen.
    /// </summary>
    /// <param name="request">Toive.</param>
    void AddGameRequest(GameRequest request);

    /// <summary>
    /// Hakee vikailmoitukset uusin ensin, sivu kerrallaan.
    /// </summary>
    /// <param name="skip">Ohitettavien määrä.</param>
    /// <param name="take">Enimmäismäärä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Ilmoitukset ja kokonaismäärä.</returns>
    Task<(IReadOnlyList<FaultReport> Items, int Total)> ListFaultReportsAsync(int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää vikailmoituksen.
    /// </summary>
    /// <param name="report">Ilmoitus.</param>
    void AddFaultReport(FaultReport report);

    /// <summary>
    /// Hakee tiedotteet uusin ensin, sivu kerrallaan.
    /// </summary>
    /// <param name="skip">Ohitettavien määrä.</param>
    /// <param name="take">Enimmäismäärä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tiedotteet ja kokonaismäärä.</returns>
    Task<(IReadOnlyList<NewsPost> Items, int Total)> ListNewsAsync(int skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää tiedotteen.
    /// </summary>
    /// <param name="post">Tiedote.</param>
    void AddNews(NewsPost post);

    /// <summary>
    /// Hakee tiedotteen.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tiedote tai <c>null</c>.</returns>
    Task<NewsPost?> FindNewsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Poistaa tiedotteen.
    /// </summary>
    /// <param name="post">Tiedote.</param>
    void RemoveNews(NewsPost post);

    /// <summary>
    /// Hakee kuvien tiedot ilman tavuja, vanhin ensin (ADR 0008).
    /// </summary>
    /// <param name="kind">Laji tai <c>null</c> kaikille.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Kuvat.</returns>
    Task<IReadOnlyList<RoomImage>> ListImagesAsync(ImageKind? kind, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee kuvan tiedot ilman tavuja.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Kuva tai <c>null</c>.</returns>
    Task<RoomImage?> FindImageAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee kuvan tavut.
    /// </summary>
    /// <param name="id">Tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tavut tai <c>null</c>.</returns>
    Task<byte[]?> FindImageDataAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää kuvan ja sen tavut.
    /// </summary>
    /// <param name="image">Kuva.</param>
    /// <param name="data">Tavut.</param>
    void AddImage(RoomImage image, byte[] data);

    /// <summary>
    /// Poistaa kuvan ja sen tavut.
    /// </summary>
    /// <param name="image">Kuva.</param>
    void RemoveImage(RoomImage image);
}
