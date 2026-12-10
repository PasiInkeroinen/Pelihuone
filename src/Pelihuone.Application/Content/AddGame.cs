using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Lisää peli (spec 009 kriteerit 5, 7, 8; tilaus X5). Sääntö 20: vain admin.
/// </summary>
public sealed class AddGame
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
    public AddGame(ICatalogRepository catalog, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lisää pelin asennuksineen.
    /// </summary>
    /// <param name="command">Nimi, kuvaus ja asennukset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Peli tai sääntövirhe.</returns>
    public Task<Result<GameView>> Execute(AddGameCommand command, CancellationToken cancellationToken)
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

        Result<Game> game = Game.Create(command.Name, command.Description, installations.Value);
        if (game.IsFailure)
        {
            return Task.FromResult(Result<GameView>.Fail(game.Violation));
        }

        return _unitOfWork.RunAsync(() =>
        {
            _catalog.AddGame(game.Value);
            return Task.FromResult(Result<GameView>.Ok(GameView.From(game.Value)));
        }, cancellationToken);
    }
}
