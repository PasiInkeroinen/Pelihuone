using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Aseta pisteen tila (spec 007 kriteerit 6, 7, 12). Sääntö 6: huollossa olevaa ei voi varata; olemassa olevat varaukset eivät muutu (havainnot.md).
/// </summary>
public sealed class SetStationStatus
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
    public SetStationStatus(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa tilan käytössä tai huollossa. Poisto tehdään use casella <see cref="RemoveStation"/>.
    /// </summary>
    /// <param name="command">Tunnus ja tila.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Muutettu piste tai sääntövirhe.</returns>
    public Task<Result<StationView>> Execute(SetStationStatusCommand command, CancellationToken cancellationToken)
    {
        if (command.Status == StationStatus.Removed)
        {
            return Task.FromResult(Result<StationView>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Pisteen poisto tehdään poistopyynnöllä.")));
        }

        return StationChanges.RunAsync(_rooms, _unitOfWork, _currentUser, command.Code, station => Task.FromResult(station.SetStatus(command.Status)), cancellationToken);
    }
}
