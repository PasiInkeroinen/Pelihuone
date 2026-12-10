using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Listaa vikailmoitukset uusin ensin (spec 009 kriteeri 14). Sääntö 20: vain admin.
/// </summary>
public sealed class ListFaultReports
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
    public ListFaultReports(ICatalogRepository catalog, IUserRepository users, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _users = users;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Listaa ilmoitukset.
    /// </summary>
    /// <param name="query">Sivu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Sivu ilmoituksia tai sääntövirhe.</returns>
    public async Task<Result<Page<FaultReportView>>> Execute(PageQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Result<Page<FaultReportView>>.Fail(adminId.Violation);
        }

        Result paging = Paging.Check(query.PageNumber, query.PageSize);
        if (paging.IsFailure)
        {
            return Result<Page<FaultReportView>>.Fail(paging.Violation);
        }

        (IReadOnlyList<FaultReport> items, int total) = await _catalog.ListFaultReportsAsync((query.PageNumber - 1) * query.PageSize, query.PageSize, cancellationToken);
        IReadOnlyDictionary<Guid, string?> names = await _users.FindDisplayNamesAsync(items.Select(r => r.UserId).Distinct().ToArray(), cancellationToken);
        List<FaultReportView> views = items
            .Select(r => new FaultReportView(r.Id, r.StationCode, r.Description, names.TryGetValue(r.UserId, out string? name) ? name : null, r.CreatedAt))
            .ToList();
        return Result<Page<FaultReportView>>.Ok(new Page<FaultReportView>(views, query.PageNumber, query.PageSize, total));
    }
}
