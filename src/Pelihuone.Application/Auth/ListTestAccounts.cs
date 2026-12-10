using Pelihuone.Application.Shared;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Listaa testikäyttäjät kirjautumisnäkymää varten (spec 015 kriteerit 1 ja 7). Kun ominaisuus ei ole käytössä, reittiä ei ole.
/// </summary>
public sealed class ListTestAccounts
{
    private readonly TestAccounts _accounts;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="accounts">Käytössä olevat testikäyttäjät.</param>
    public ListTestAccounts(TestAccounts accounts)
    {
        _accounts = accounts;
    }

    /// <summary>
    /// Palauttaa testikäyttäjät.
    /// </summary>
    /// <param name="query">Pyyntö.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Testikäyttäjät tai <c>ei-loydy</c>, kun ominaisuus ei ole käytössä.</returns>
    public Task<Result<IReadOnlyList<TestAccount>>> Execute(ListTestAccountsQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.Enabled
            ? Result<IReadOnlyList<TestAccount>>.Ok(_accounts.All)
            : Result<IReadOnlyList<TestAccount>>.Fail(Permissions.NotFound("Testikäyttäjät eivät ole käytössä.")));
}
