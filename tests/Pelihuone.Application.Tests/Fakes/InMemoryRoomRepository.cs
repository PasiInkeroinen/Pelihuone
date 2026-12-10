using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Pelihuone, pelipisteet ja huoneen säännöt muistissa.
/// </summary>
internal sealed class InMemoryRoomRepository : IRoomRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Tila.</param>
    /// <param name="unitOfWork">Yksikkö, johon lisäykset kerätään.</param>
    internal InMemoryRoomRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<GameRoom> GetRoomAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Room;
    }

    /// <inheritdoc />
    public async Task<GamingStation?> FindStationAsync(string code, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Stations.FirstOrDefault(s => s.Code == code);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GamingStation>> ListStationsAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Stations.Where(s => s.Status != StationStatus.Removed).OrderBy(s => s.Code, StringComparer.Ordinal).ToList();
    }

    /// <inheritdoc />
    public void AddStation(GamingStation station) => _unitOfWork.Stage(() => _database.Stations.Add(station));

    /// <inheritdoc />
    public async Task<RoomGuidelines?> FindCurrentGuidelinesAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Guidelines.OrderByDescending(g => g.Version).FirstOrDefault();
    }

    /// <inheritdoc />
    public void AddGuidelines(RoomGuidelines guidelines) => _unitOfWork.Stage(() => _database.Guidelines.Add(guidelines));
}
