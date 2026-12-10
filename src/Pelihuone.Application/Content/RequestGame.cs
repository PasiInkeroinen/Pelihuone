using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Content;

/// <summary>
/// Lisää pelitoive toivelistalle (spec 009 kriteerit 9–11). Sääntö 20: kirjautunut.
/// </summary>
public sealed class RequestGame
{
    private readonly ICatalogRepository _catalog;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public RequestGame(ICatalogRepository catalog, IUserRepository users, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _users = users;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lisää toiveen.
    /// </summary>
    /// <param name="command">Peli ja perustelu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Toive tai sääntövirhe.</returns>
    public Task<Result<GameRequestView>> Execute(RequestGameCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<GameRequestView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            Result<GameRequest> request = GameRequest.Create(userId.Value, command.Title, command.Reason, _clock.Now());
            if (request.IsFailure)
            {
                return Result<GameRequestView>.Fail(request.Violation);
            }

            _catalog.AddGameRequest(request.Value);
            User? user = await _users.FindByIdAsync(userId.Value, cancellationToken);
            return Result<GameRequestView>.Ok(new GameRequestView(request.Value.Id, request.Value.Title, request.Value.Reason, user?.DisplayName, request.Value.CreatedAt));
        }, cancellationToken);
    }
}
