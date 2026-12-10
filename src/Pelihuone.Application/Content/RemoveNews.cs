using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Poista tiedote (spec 014 kriteeri 6). Toteuttaa säännön 20: vain admin.
/// </summary>
public sealed class RemoveNews
{
    private readonly ICatalogRepository _catalog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public RemoveNews(ICatalogRepository catalog, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Poistaa tiedotteen.
    /// </summary>
    /// <param name="command">Tiedotteen tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Poistetun tiedotteen tunniste tai sääntövirhe.</returns>
    public Task<Result<Guid>> Execute(RemoveNewsCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(adminId);
        }

        return _unitOfWork.RunAsync(async () =>
        {
            NewsPost? post = await _catalog.FindNewsAsync(command.NewsId, cancellationToken);
            if (post is null)
            {
                return Result<Guid>.Fail(Permissions.NotFound("Tiedotetta ei ole."));
            }

            _catalog.RemoveNews(post);
            return Result<Guid>.Ok(post.Id);
        }, cancellationToken);
    }
}
