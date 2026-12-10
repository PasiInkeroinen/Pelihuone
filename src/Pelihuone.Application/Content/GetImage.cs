using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Hakee kuvan tavut (spec 013 kriteeri 2). Kuka tahansa.
/// </summary>
public sealed class GetImage
{
    private readonly ICatalogRepository _catalog;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    public GetImage(ICatalogRepository catalog)
    {
        _catalog = catalog;
    }

    /// <summary>
    /// Hakee kuvan.
    /// </summary>
    /// <param name="query">Kuvan tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tavut ja tyyppi tai sääntövirhe <c>ei-loydy</c>.</returns>
    public async Task<Result<ImageContent>> Execute(GetImageQuery query, CancellationToken cancellationToken)
    {
        RoomImage? image = await _catalog.FindImageAsync(query.ImageId, cancellationToken);
        byte[]? data = image is null ? null : await _catalog.FindImageDataAsync(image.Id, cancellationToken);
        return image is null || data is null
            ? Result<ImageContent>.Fail(Permissions.NotFound("Kuvaa ei ole."))
            : Result<ImageContent>.Ok(new ImageContent(image.Id, image.ContentType, data));
    }
}
