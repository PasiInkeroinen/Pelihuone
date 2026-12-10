using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Tapahtumien tallennus SQLiteen.
/// </summary>
public sealed class EfRoomEventRepository : IRoomEventRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfRoomEventRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<RoomEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.RoomEvents.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<RoomEvent>> FindActiveOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await Active()
            .Where(e => e.Slot.Start < to && from < e.Slot.End)
            .OrderBy(e => e.Slot.Start)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<RoomEvent> Items, int Total)> ListActiveFromAsync(DateTimeOffset from, int skip, int take, CancellationToken cancellationToken)
    {
        IQueryable<RoomEvent> query = Active().Where(e => e.Slot.End > from);
        int total = await query.CountAsync(cancellationToken);
        List<RoomEvent> items = await query.OrderBy(e => e.Slot.Start).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public void Add(RoomEvent roomEvent) => _db.RoomEvents.Add(roomEvent);

    private IQueryable<RoomEvent> Active() => _db.RoomEvents.Where(e => e.CancelledAt == null);
}
