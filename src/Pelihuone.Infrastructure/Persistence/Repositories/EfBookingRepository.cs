using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Varausten tallennus SQLiteen. "Voimassa" on tallennettu tila <c>Active</c>; päättynyttä tilaa ei tallenneta (kielto 6).
/// </summary>
public sealed class EfBookingRepository : IBookingRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfBookingRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<Booking?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveForStationAsync(string stationCode, TimeSlot slot, CancellationToken cancellationToken) =>
        await Active()
            .Where(b => b.StationCode == stationCode && b.Slot.Start < slot.End && slot.Start < b.Slot.End)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveUsingSharedTvAsync(TimeSlot slot, CancellationToken cancellationToken) =>
        await Active()
            .Where(b => b.UsesSharedTv && b.Slot.Start < slot.End && slot.Start < b.Slot.End)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await Active()
            .Where(b => b.Slot.Start < to && from < b.Slot.End)
            .OrderBy(b => b.Slot.Start)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindActiveForUserAsync(Guid userId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await Active()
            .Where(b => b.UserId == userId && b.Slot.Start < to && from < b.Slot.End)
            .OrderBy(b => b.Slot.Start)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Booking>> FindCancelledOverlappingAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await _db.Bookings
            .Where(b => b.Status == BookingStatus.Cancelled && b.Slot.Start < to && from < b.Slot.End)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(Booking booking) => _db.Bookings.Add(booking);

    private IQueryable<Booking> Active() => _db.Bookings.Where(b => b.Status != BookingStatus.Cancelled);
}
