using Pelihuone.Application.Content;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Kuvan tiedot ilman tavuja (spec 013). Tavut haetaan osoitteesta <c>osoite</c>.
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Kind">Laji: <c>tila</c> tai <c>pohjapiirros</c>.</param>
/// <param name="Caption">Kuvateksti.</param>
/// <param name="ContentType">Sisältötyyppi.</param>
/// <param name="Size">Koko tavuina.</param>
/// <param name="UploadedAt">Lisäyshetki UTC:nä.</param>
/// <param name="Url">Kuvan osoite.</param>
public sealed record ImageResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("laji")] string Kind,
    [property: JsonPropertyName("kuvateksti")] string Caption,
    [property: JsonPropertyName("tyyppi")] string ContentType,
    [property: JsonPropertyName("koko")] long Size,
    [property: JsonPropertyName("lisatty")] string UploadedAt,
    [property: JsonPropertyName("osoite")] string Url)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Kuva.</param>
    /// <returns>Vastaus.</returns>
    public static ImageResponse From(RoomImageView view) => new(
        view.Id,
        Wire.ImageKind(view.Kind),
        view.Caption,
        view.ContentType,
        view.Size,
        Wire.Instant(view.UploadedAt),
        $"/api/v1/kuvat/{view.Id}");
}
