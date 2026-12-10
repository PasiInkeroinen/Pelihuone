using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Muokkaa peliä (spec 014 kriteeri 5). Toteuttaa säännön 20: vain admin.
/// </summary>
public sealed class UpdateGame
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
    public UpdateGame(ICatalogRepository catalog, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Korvaa pelin nimen, kuvauksen ja asennukset.
    /// </summary>
    /// <param name="command">Peli ja uudet tiedot.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Muokattu peli tai sääntövirhe.</returns>
    public Task<Result<GameView>> Execute(UpdateGameCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<GameView>.Fail(adminId.Violation));
        }

        Result<IReadOnlyList<Installation>> installations = GameInstallations.Create(command.Installations);
        if (installations.IsFailure)
        {
            return Task.FromResult(Result<GameView>.Fail(installations.Violation));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            Game? game = await _catalog.FindGameAsync(command.GameId, cancellationToken);
            if (game is null)
            {
                return Result<GameView>.Fail(Permissions.NotFound("Peliä ei ole."));
            }

            Result updated = game.Update(command.Name, command.Description, installations.Value);
            return updated.IsFailure ? Result<GameView>.Fail(updated.Violation) : Result<GameView>.Ok(GameView.From(game));
        }, cancellationToken);
    }
}
