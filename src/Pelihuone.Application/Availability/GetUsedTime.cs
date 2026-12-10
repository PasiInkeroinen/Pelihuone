using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Availability;

/// <summary>
/// Laskettu näkymä: oma käytetty aika päivältä (sääntö 16, spec 001 kriteeri 35). Ei tallenneta (kielto 6).
/// </summary>
public sealed class GetUsedTime
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone.</param>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public GetUsedTime(IRoomRepository rooms, IBookingRepository bookings, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _bookings = bookings;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Laskee käytetyn ajan ja jäljellä olevan kiintiön.
    /// </summary>
    /// <param name="query">Päivä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käytetty aika tai sääntövirhe <c>kirjautuminen-puuttuu</c>.</returns>
    public async Task<Result<UsedTimeView>> Execute(GetUsedTimeQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Result<UsedTimeView>.Fail(userId.Violation);
        }

        DateTimeOffset now = _clock.Now();
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        (DateTimeOffset dayStart, DateTimeOffset dayEnd) = room.DayBounds(query.Day);
        IReadOnlyList<Booking> own = await _bookings.FindActiveForUserAsync(userId.Value, dayStart, dayEnd, cancellationToken);

        TimeSpan used = UsedTime.Within(own.Where(b => b.IsActive(now)).Select(b => b.Slot), dayStart, dayEnd);
        TimeSpan quota = room.Policy.DailyQuota;
        TimeSpan remaining = used >= quota ? TimeSpan.Zero : quota - used;
        return Result<UsedTimeView>.Ok(new UsedTimeView(query.Day, used, quota, remaining));
    }
}
