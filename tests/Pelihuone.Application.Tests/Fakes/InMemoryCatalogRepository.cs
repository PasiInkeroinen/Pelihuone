using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Sisältö muistissa: pelit, toiveet, vikailmoitukset, tiedotteet ja kuvat. Muutokset näkyvät vasta, kun yksikkö hyväksytään.
/// </summary>
internal sealed class InMemoryCatalogRepository : ICatalogRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Muistitietokanta.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    internal InMemoryCatalogRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Game>> ListGamesAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Games.OrderBy(g => g.Name, StringComparer.Ordinal).ToList();
    }

    /// <inheritdoc />
    public void AddGame(Game game) => _unitOfWork.Stage(() => _database.Games.Add(game));

    /// <inheritdoc />
    public async Task<Game?> FindGameAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Games.FirstOrDefault(g => g.Id == id);
    }

    /// <inheritdoc />
    public void RemoveGame(Game game) => _unitOfWork.Stage(() => _database.Games.Remove(game));

    /// <inheritdoc />
    public async Task<(IReadOnlyList<GameRequest> Items, int Total)> ListGameRequestsAsync(int skip, int take, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return Page(_database.GameRequests.OrderByDescending(r => r.CreatedAt), skip, take);
    }

    /// <inheritdoc />
    public void AddGameRequest(GameRequest request) => _unitOfWork.Stage(() => _database.GameRequests.Add(request));

    /// <inheritdoc />
    public async Task<(IReadOnlyList<FaultReport> Items, int Total)> ListFaultReportsAsync(int skip, int take, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return Page(_database.FaultReports.OrderByDescending(r => r.CreatedAt), skip, take);
    }

    /// <inheritdoc />
    public void AddFaultReport(FaultReport report) => _unitOfWork.Stage(() => _database.FaultReports.Add(report));

    /// <inheritdoc />
    public async Task<(IReadOnlyList<NewsPost> Items, int Total)> ListNewsAsync(int skip, int take, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return Page(_database.NewsPosts.OrderByDescending(n => n.PublishedAt), skip, take);
    }

    /// <inheritdoc />
    public void AddNews(NewsPost post) => _unitOfWork.Stage(() => _database.NewsPosts.Add(post));

    /// <inheritdoc />
    public async Task<NewsPost?> FindNewsAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.NewsPosts.FirstOrDefault(n => n.Id == id);
    }

    /// <inheritdoc />
    public void RemoveNews(NewsPost post) => _unitOfWork.Stage(() => _database.NewsPosts.Remove(post));

    /// <inheritdoc />
    public async Task<IReadOnlyList<RoomImage>> ListImagesAsync(ImageKind? kind, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Images.Where(i => kind is null || i.Kind == kind).OrderBy(i => i.UploadedAt).ToList();
    }

    /// <inheritdoc />
    public async Task<RoomImage?> FindImageAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Images.FirstOrDefault(i => i.Id == id);
    }

    /// <inheritdoc />
    public async Task<byte[]?> FindImageDataAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.ImageData.TryGetValue(id, out byte[]? data) ? data : null;
    }

    /// <inheritdoc />
    public void AddImage(RoomImage image, byte[] data) => _unitOfWork.Stage(() =>
    {
        _database.Images.Add(image);
        _database.ImageData[image.Id] = data;
    });

    /// <inheritdoc />
    public void RemoveImage(RoomImage image) => _unitOfWork.Stage(() =>
    {
        _database.Images.Remove(image);
        _database.ImageData.Remove(image.Id);
    });

    private static (IReadOnlyList<T> Items, int Total) Page<T>(IEnumerable<T> ordered, int skip, int take)
    {
        List<T> all = ordered.ToList();
        return (all.Skip(skip).Take(take).ToList(), all.Count);
    }
}
