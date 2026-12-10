using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Varaukset listassa. Lukiessa annetaan vuoro muille, jotta rinnakkaiset kutsut todella lomittuvat.
/// </summary>
internal sealed class InMemoryBookingRepository : IBookingRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Tila.</param>
    /// <param name="unitOfWork">Yksikkö, johon lisäykset kerätään.</param>
    internal InMemoryBookingRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Booking?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Bookings.FirstOrDefault(b => b.Id == id);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveForStationAsync(string stationCode, TimeSlot slot, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return Active().Where(b => b.StationCode == stationCode && b.Slot.Overlaps(slot)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveUsingSharedTvAsync(TimeSlot slot, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return Active().Where(b => b.UsesSharedTv && b.Slot.Overlaps(slot)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return Active().Where(b => b.Slot.Start < to && from < b.Slot.End).OrderBy(b => b.Slot.Start).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveForUserAsync(Guid userId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return Active().Where(b => b.UserId == userId && b.Slot.Start < to && from < b.Slot.End).OrderBy(b => b.Slot.Start).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindCancelledOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Bookings.Where(b => b.Status == BookingStatus.Cancelled && b.Slot.Start < to && from < b.Slot.End).ToList();
    }

    /// <inheritdoc />
    public void Add(Booking booking) => _unitOfWork.Stage(() => _database.Bookings.Add(booking));

    private IEnumerable<Booking> Active() => _database.Bookings.Where(b => b.Status != BookingStatus.Cancelled);
}
