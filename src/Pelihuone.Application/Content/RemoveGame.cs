using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Poista peli (spec 014 kriteeri 5). Toteuttaa säännön 20: vain admin.
/// </summary>
public sealed class RemoveGame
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
    public RemoveGame(ICatalogRepository catalog, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Poistaa pelin asennuksineen.
    /// </summary>
    /// <param name="command">Pelin tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Poistetun pelin tunniste tai sääntövirhe.</returns>
    public Task<Result<Guid>> Execute(RemoveGameCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(adminId);
        }

        return _unitOfWork.RunAsync(async () =>
        {
            Game? game = await _catalog.FindGameAsync(command.GameId, cancellationToken);
            if (game is null)
            {
                return Result<Guid>.Fail(Permissions.NotFound("Peliä ei ole."));
            }

            _catalog.RemoveGame(game);
            return Result<Guid>.Ok(game.Id);
        }, cancellationToken);
    }
}
