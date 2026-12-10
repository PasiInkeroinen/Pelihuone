using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Listaa tiedotteet uusin ensin (spec 009 kriteerit 15 ja 17). Kuka tahansa.
/// </summary>
public sealed class ListNews
{
    private readonly ICatalogRepository _catalog;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    public ListNews(ICatalogRepository catalog)
    {
        _catalog = catalog;
    }

    /// <summary>
    /// Listaa tiedotteet.
    /// </summary>
    /// <param name="query">Sivu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Sivu tiedotteita tai sääntövirhe.</returns>
    public async Task<Result<Page<NewsView>>> Execute(PageQuery query, CancellationToken cancellationToken)
    {
        Result paging = Paging.Check(query.PageNumber, query.PageSize);
        if (paging.IsFailure)
        {
            return Result<Page<NewsView>>.Fail(paging.Violation);
        }

        (IReadOnlyList<NewsPost> items, int total) = await _catalog.ListNewsAsync((query.PageNumber - 1) * query.PageSize, query.PageSize, cancellationToken);
        return Result<Page<NewsView>>.Ok(new Page<NewsView>(items.Select(NewsView.From).ToList(), query.PageNumber, query.PageSize, total));
    }
}
