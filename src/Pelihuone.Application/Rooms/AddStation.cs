using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Lisää pelipiste (spec 007 kriteerit 2–5). Toteuttaa säännöt 20 (vain admin) ja 26 (tunnus yksilöllinen, myös poistettujen kesken).
/// </summary>
public sealed class AddStation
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
    public AddStation(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lisää pisteen käyttöön.
    /// </summary>
    /// <param name="command">Tunnus ja alusta.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Uusi piste tai sääntövirhe.</returns>
    public Task<Result<StationView>> Execute(AddStationCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<StationView>.Fail(adminId.Violation));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            Result<GamingStation> station = GamingStation.Create(command.Code, command.Platform, null);
            if (station.IsFailure)
            {
                return Result<StationView>.Fail(station.Violation);
            }

            // Sääntö 26: poistetunkin pisteen tunnus on varattu, jotta vanhat varaukset eivät sekoitu uuteen pisteeseen.
            if (await _rooms.FindStationAsync(station.Value.Code, cancellationToken) is not null)
            {
                return Result<StationView>.Fail(new RuleViolation(
                    RuleCodes.StationCodeTaken,
                    $"Tunnus {station.Value.Code} on jo käytössä.",
                    new Dictionary<string, string> { ["pelipiste"] = station.Value.Code }));
            }

            _rooms.AddStation(station.Value);
            return Result<StationView>.Ok(StationView.From(station.Value));
        }, cancellationToken);
    }
}
