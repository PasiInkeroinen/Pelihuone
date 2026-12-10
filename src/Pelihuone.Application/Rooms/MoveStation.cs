using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Siirrä pelipiste huoneessa (spec 007 kriteerit 8 ja 9). Sijainti on tieto pohjapiirrosta varten; säännöt eivät käytä sitä.
/// </summary>
public sealed class MoveStation
{
    private readonly IRoomRepository _rooms;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelipisteet.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public MoveStation(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa pisteen sijainnin.
    /// </summary>
    /// <param name="command">Tunnus ja sijainti.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Siirretty piste tai sääntövirhe.</returns>
    public Task<Result<StationView>> Execute(MoveStationCommand command, CancellationToken cancellationToken) =>
        StationChanges.RunAsync(_rooms, _unitOfWork, _currentUser, command.Code, station =>
        {
            Result<Position> position = Position.Create(command.X, command.Y);
            return Task.FromResult(position.IsFailure ? Result.Fail(position.Violation) : station.MoveTo(position.Value));
        }, cancellationToken);
}
