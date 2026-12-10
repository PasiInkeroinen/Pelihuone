using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Listaa pelitoiveet uusin ensin (spec 009 kriteeri 9). Sääntö 20: kirjautunut; sääntö 25: toivoja näyttönimenä.
/// </summary>
public sealed class ListGameRequests
{
    private readonly ICatalogRepository _catalog;
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public ListGameRequests(ICatalogRepository catalog, IUserRepository users, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _users = users;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Listaa toiveet.
    /// </summary>
    /// <param name="query">Sivu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Sivu toiveita tai sääntövirhe.</returns>
    public async Task<Result<Page<GameRequestView>>> Execute(PageQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Result<Page<GameRequestView>>.Fail(userId.Violation);
        }

        Result paging = Paging.Check(query.PageNumber, query.PageSize);
        if (paging.IsFailure)
        {
            return Result<Page<GameRequestView>>.Fail(paging.Violation);
        }

        (IReadOnlyList<GameRequest> items, int total) = await _catalog.ListGameRequestsAsync((query.PageNumber - 1) * query.PageSize, query.PageSize, cancellationToken);
        IReadOnlyDictionary<Guid, string?> names = await _users.FindDisplayNamesAsync(items.Select(r => r.UserId).Distinct().ToArray(), cancellationToken);
        List<GameRequestView> views = items
            .Select(r => new GameRequestView(r.Id, r.Title, r.Reason, names.TryGetValue(r.UserId, out string? name) ? name : null, r.CreatedAt))
            .ToList();
        return Result<Page<GameRequestView>>.Ok(new Page<GameRequestView>(views, query.PageNumber, query.PageSize, total));
    }
}
