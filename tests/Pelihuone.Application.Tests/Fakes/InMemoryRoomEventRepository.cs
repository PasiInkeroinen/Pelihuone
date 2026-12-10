using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Tapahtumat listassa.
/// </summary>
internal sealed class InMemoryRoomEventRepository : IRoomEventRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Tila.</param>
    /// <param name="unitOfWork">Yksikkö, johon lisäykset kerätään.</param>
    internal InMemoryRoomEventRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<RoomEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.RoomEvents.FirstOrDefault(e => e.Id == id);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RoomEvent>> FindActiveOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.RoomEvents.Where(e => e.IsActive && e.Slot.Start < to && from < e.Slot.End).OrderBy(e => e.Slot.Start).ToList();
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<RoomEvent> Items, int Total)> ListActiveFromAsync(DateTimeOffset from, int skip, int take, CancellationToken cancellationToken)
    {
        await Task.Yield();
        List<RoomEvent> all = _database.RoomEvents.Where(e => e.IsActive && e.Slot.End > from).OrderBy(e => e.Slot.Start).ToList();
        return (all.Skip(skip).Take(take).ToList(), all.Count);
    }

    /// <inheritdoc />
    public void Add(RoomEvent roomEvent) => _unitOfWork.Stage(() => _database.RoomEvents.Add(roomEvent));
}
