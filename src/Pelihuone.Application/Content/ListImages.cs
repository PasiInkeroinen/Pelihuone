using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Listaa kuvien tiedot ilman tavuja (spec 013 kriteerit 2 ja 10). Kuka tahansa.
/// </summary>
public sealed class ListImages
{
    private readonly ICatalogRepository _catalog;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    public ListImages(ICatalogRepository catalog)
    {
        _catalog = catalog;
    }

    /// <summary>
    /// Listaa kuvat vanhin ensin.
    /// </summary>
    /// <param name="query">Laji tai kaikki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Kuvat.</returns>
    public async Task<Result<IReadOnlyList<RoomImageView>>> Execute(ListImagesQuery query, CancellationToken cancellationToken)
    {
        IReadOnlyList<RoomImage> images = await _catalog.ListImagesAsync(query.Kind, cancellationToken);
        return Result<IReadOnlyList<RoomImageView>>.Ok(images.Select(RoomImageView.From).ToList());
    }
}
