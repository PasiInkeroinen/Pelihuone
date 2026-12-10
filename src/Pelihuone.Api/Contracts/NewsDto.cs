using Pelihuone.Application.Content;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Tiedote (pyynnössä vain otsikko ja teksti).
/// </summary>
/// <param name="Id">Tunniste; ei pyynnössä.</param>
/// <param name="Title">Otsikko.</param>
/// <param name="Body">Teksti.</param>
/// <param name="PublishedAt">Julkaisuhetki; ei pyynnössä.</param>
public sealed record NewsDto(
    [property: JsonPropertyName("id")] Guid? Id,
    [property: JsonPropertyName("otsikko")] string? Title,
    [property: JsonPropertyName("teksti")] string? Body,
    [property: JsonPropertyName("julkaistu")] string? PublishedAt)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Tiedote.</param>
    /// <returns>Vastaus.</returns>
    public static NewsDto From(NewsView view) => new(view.Id, view.Title, view.Body, Wire.Instant(view.PublishedAt));
}
