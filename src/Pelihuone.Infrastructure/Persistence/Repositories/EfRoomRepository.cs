using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Pelihuoneen, pelipisteiden ja huoneen sääntöjen tallennus SQLiteen.
/// </summary>
public sealed class EfRoomRepository : IRoomRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfRoomRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<GameRoom> GetRoomAsync(CancellationToken cancellationToken) =>
        await _db.Rooms.SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("Pelihuonetta ei ole alustettu konfiguraatiosta.");

    /// <inheritdoc />
    public Task<GamingStation?> FindStationAsync(string code, CancellationToken cancellationToken) =>
        _db.Stations.FirstOrDefaultAsync(s => s.Code == code, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<GamingStation>> ListStationsAsync(CancellationToken cancellationToken) =>
        await _db.Stations.Where(s => s.Status != StationStatus.Removed).OrderBy(s => s.Code).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void AddStation(GamingStation station) => _db.Stations.Add(station);

    /// <inheritdoc />
    public Task<RoomGuidelines?> FindCurrentGuidelinesAsync(CancellationToken cancellationToken) =>
        _db.Guidelines.OrderByDescending(g => g.Version).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public void AddGuidelines(RoomGuidelines guidelines) => _db.Guidelines.Add(guidelines);
}
