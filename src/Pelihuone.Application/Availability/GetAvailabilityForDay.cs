using Pelihuone.Application.Events;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Availability;

/// <summary>
/// Laskettu näkymä: päivän varatut välit pisteittäin, tapahtumat ja aikaisin alku (tilaus "tänään"; spec 001 kriteeri 49, spec 006 kriteeri 14).
/// Nimet vain kirjautuneelle (sääntö 25). Ei tallenneta (kielto 6).
/// </summary>
public sealed class GetAvailabilityForDay
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IRoomEventRepository _roomEvents;
    private readonly IUserRepository _users;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone ja pelipisteet.</param>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="users">Käyttäjät näyttönimiä varten.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public GetAvailabilityForDay(IRoomRepository rooms, IBookingRepository bookings, IRoomEventRepository roomEvents, IUserRepository users, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _bookings = bookings;
        _roomEvents = roomEvents;
        _users = users;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Laskee päivän saatavuuden.
    /// </summary>
    /// <param name="query">Päivä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Päivän saatavuus.</returns>
    public async Task<Result<DayAvailability>> Execute(GetAvailabilityForDayQuery query, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.Now();
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        (DateTimeOffset Opens, DateTimeOffset Closes)? period = room.OpenPeriod(query.Day);
        (DateTimeOffset dayStart, DateTimeOffset dayEnd) = room.DayBounds(query.Day);

        IReadOnlyList<GamingStation> stations = await _rooms.ListStationsAsync(cancellationToken);
        List<Booking> bookings = (await _bookings.FindActiveOverlappingAsync(dayStart, dayEnd, cancellationToken)).Where(b => b.IsActive(now)).ToList();
        List<RoomEvent> roomEvents = (await _roomEvents.FindActiveOverlappingAsync(dayStart, dayEnd, cancellationToken)).Where(e => e.IsActive).ToList();

        bool seesNames = Permissions.SeesNames(_currentUser);
        IReadOnlyDictionary<Guid, string?> names = seesNames
            ? await _users.FindDisplayNamesAsync(bookings.Select(b => b.UserId).Concat(roomEvents.Select(e => e.OrganizerId)).Distinct().ToArray(), cancellationToken)
            : new Dictionary<Guid, string?>();

        List<StationDay> stationDays = stations
            .Select(station => new StationDay(
                station.Code,
                station.Platform,
                station.Status,
                bookings
                    .Where(b => b.StationCode == station.Code)
                    .OrderBy(b => b.Slot.Start)
                    .Select(b => new BookedSlot(b.Slot.Start, b.Slot.End, NameOf(names, b.UserId), b.UsesSharedTv, CanManage(b) ? b.Id : null))
                    .ToList()))
            .ToList();
        List<RoomEventView> eventViews = roomEvents
            .OrderBy(e => e.Slot.Start)
            .Select(e => RoomEventView.From(e, NameOf(names, e.OrganizerId), _currentUser.Role, now))
            .ToList();

        // Käyttöliittymä ei laske aikaisinta alkua selaimen kellosta, vaan saa sen tästä (ADR 0010).
        DateTimeOffset earliestStart = room.Policy.EarliestStart(now);
        return Result<DayAvailability>.Ok(new DayAvailability(query.Day, period?.Opens, period?.Closes, earliestStart, stationDays, eventViews));
    }

    // Sääntö 21: tunnisteella voi perua, siirtää ja lopettaa, joten sen näkevät vain admin ja varaaja.
    private bool CanManage(Booking booking) =>
        _currentUser.Role == Role.Admin || (_currentUser.UserId is Guid userId && booking.UserId == userId);

    private static string? NameOf(IReadOnlyDictionary<Guid, string?> names, Guid userId) =>
        names.TryGetValue(userId, out string? name) ? name : null;
}
