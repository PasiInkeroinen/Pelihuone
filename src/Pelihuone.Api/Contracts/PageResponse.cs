using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Sivutettu lista (rajapinta.md, Paginaatio).
/// </summary>
/// <typeparam name="T">Kohteen tyyppi.</typeparam>
/// <param name="Items">Kohteet.</param>
/// <param name="PageNumber">Sivu.</param>
/// <param name="PageSize">Sivun koko.</param>
/// <param name="Total">Kaikkien kohteiden määrä.</param>
public sealed record PageResponse<T>(
    [property: JsonPropertyName("kohteet")] IReadOnlyList<T> Items,
    [property: JsonPropertyName("sivu")] int PageNumber,
    [property: JsonPropertyName("koko")] int PageSize,
    [property: JsonPropertyName("yhteensa")] int Total);
