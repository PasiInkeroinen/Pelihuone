using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Listaa pelattavat pelit (spec 009 kriteeri 6). Kuka tahansa.
/// </summary>
public sealed class ListGames
{
    private readonly ICatalogRepository _catalog;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    public ListGames(ICatalogRepository catalog)
    {
        _catalog = catalog;
    }

    /// <summary>
    /// Listaa pelit nimen mukaan.
    /// </summary>
    /// <param name="query">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pelit.</returns>
    public async Task<Result<IReadOnlyList<GameView>>> Execute(ListGamesQuery query, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<GameView>>.Ok((await _catalog.ListGamesAsync(cancellationToken)).Select(GameView.From).ToList());
}
