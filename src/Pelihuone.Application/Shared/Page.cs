namespace Pelihuone.Application.Shared;

/// <summary>
/// Yksi sivu listaa (rajapinta.md, Paginaatio).
/// </summary>
/// <typeparam name="T">Kohteen tyyppi.</typeparam>
/// <param name="Items">Sivun kohteet.</param>
/// <param name="PageNumber">Sivun numero, alkaa 1:stä.</param>
/// <param name="PageSize">Sivun koko.</param>
/// <param name="Total">Kaikkien kohteiden määrä.</param>
public sealed record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int Total);
