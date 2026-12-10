using Pelihuone.Domain.Catalog;

namespace Pelihuone.Application.Content;

/// <summary>
/// Kuvan tiedot ilman tavuja (spec 013).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Kind">Laji.</param>
/// <param name="ContentType">Sisältötyyppi.</param>
/// <param name="Size">Koko tavuina.</param>
/// <param name="Caption">Kuvateksti.</param>
/// <param name="UploadedAt">Lisäyshetki.</param>
public sealed record RoomImageView(Guid Id, ImageKind Kind, string ContentType, long Size, string Caption, DateTimeOffset UploadedAt)
{
    /// <summary>
    /// Muodostaa näkymän.
    /// </summary>
    /// <param name="image">Kuva.</param>
    /// <returns>Näkymä.</returns>
    public static RoomImageView From(RoomImage image) =>
        new(image.Id, image.Kind, image.ContentType, image.Size, image.Caption, image.UploadedAt);
}
