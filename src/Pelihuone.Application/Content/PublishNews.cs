using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Julkaise tiedote (spec 009 kriteerit 15 ja 16). Sääntö 20: vain admin. Tiedotteesta ei lähetetä ilmoitusta (sääntö 27 ei nimeä sitä).
/// </summary>
public sealed class PublishNews
{
    private readonly ICatalogRepository _catalog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public PublishNews(ICatalogRepository catalog, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Julkaisee tiedotteen.
    /// </summary>
    /// <param name="command">Otsikko ja teksti.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tiedote tai sääntövirhe.</returns>
    public Task<Result<NewsView>> Execute(PublishNewsCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<NewsView>.Fail(adminId.Violation));
        }

        Result<NewsPost> post = NewsPost.Create(command.Title, command.Body, adminId.Value, _clock.Now());
        if (post.IsFailure)
        {
            return Task.FromResult(Result<NewsView>.Fail(post.Violation));
        }

        return _unitOfWork.RunAsync(() =>
        {
            _catalog.AddNews(post.Value);
            return Task.FromResult(Result<NewsView>.Ok(NewsView.From(post.Value)));
        }, cancellationToken);
    }
}
