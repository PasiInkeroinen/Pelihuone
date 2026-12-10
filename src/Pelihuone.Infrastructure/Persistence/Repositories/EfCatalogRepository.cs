using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Sisällön tallennus SQLiteen (spec 009).
/// </summary>
public sealed class EfCatalogRepository : ICatalogRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfCatalogRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Game>> ListGamesAsync(CancellationToken cancellationToken) =>
        await _db.Games.OrderBy(g => g.Name).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void AddGame(Game game) => _db.Games.Add(game);

    /// <inheritdoc />
    public Task<Game?> FindGameAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Games.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    /// <inheritdoc />
    public void RemoveGame(Game game) => _db.Games.Remove(game);

    /// <inheritdoc />
    public Task<(IReadOnlyList<GameRequest> Items, int Total)> ListGameRequestsAsync(int skip, int take, CancellationToken cancellationToken) =>
        PageAsync(_db.GameRequests.OrderByDescending(r => r.CreatedAt), skip, take, cancellationToken);

    /// <inheritdoc />
    public void AddGameRequest(GameRequest request) => _db.GameRequests.Add(request);

    /// <inheritdoc />
    public Task<(IReadOnlyList<FaultReport> Items, int Total)> ListFaultReportsAsync(int skip, int take, CancellationToken cancellationToken) =>
        PageAsync(_db.FaultReports.OrderByDescending(r => r.CreatedAt), skip, take, cancellationToken);

    /// <inheritdoc />
    public void AddFaultReport(FaultReport report) => _db.FaultReports.Add(report);

    /// <inheritdoc />
    public Task<(IReadOnlyList<NewsPost> Items, int Total)> ListNewsAsync(int skip, int take, CancellationToken cancellationToken) =>
        PageAsync(_db.NewsPosts.OrderByDescending(n => n.PublishedAt), skip, take, cancellationToken);

    /// <inheritdoc />
    public void AddNews(NewsPost post) => _db.NewsPosts.Add(post);

    /// <inheritdoc />
    public Task<NewsPost?> FindNewsAsync(Guid id, CancellationToken cancellationToken) =>
        _db.NewsPosts.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    /// <inheritdoc />
    public void RemoveNews(NewsPost post) => _db.NewsPosts.Remove(post);

    /// <inheritdoc />
    public async Task<IReadOnlyList<RoomImage>> ListImagesAsync(ImageKind? kind, CancellationToken cancellationToken) =>
        await _db.RoomImages.Where(i => kind == null || i.Kind == kind).OrderBy(i => i.UploadedAt).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<RoomImage?> FindImageAsync(Guid id, CancellationToken cancellationToken) =>
        _db.RoomImages.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<byte[]?> FindImageDataAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.RoomImageContents.Where(c => c.ImageId == id).Select(c => c.Data).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public void AddImage(RoomImage image, byte[] data)
    {
        _db.RoomImages.Add(image);
        _db.RoomImageContents.Add(new RoomImageContent(image.Id, data));
    }

    /// <inheritdoc />
    public void RemoveImage(RoomImage image)
    {
        // Tavut poistuvat tietokannan kaskadilla (RoomImageContents → RoomImages).
        _db.RoomImages.Remove(image);
    }

    private static async Task<(IReadOnlyList<T> Items, int Total)> PageAsync<T>(IOrderedQueryable<T> query, int skip, int take, CancellationToken cancellationToken)
    {
        int total = await query.CountAsync(cancellationToken);
        List<T> items = await query.Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }
}
