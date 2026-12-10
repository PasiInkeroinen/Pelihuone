using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Availability;

/// <summary>
/// Laskettu näkymä: mikä on vapaana juuri nyt (tilaus; spec 001 kriteeri 48, spec 002 kriteeri 26).
/// Lasketaan varauksista, tapahtumista ja aukioloajasta joka kysymyksellä (kielto 6). Nimet vain kirjautuneelle (sääntö 25).
/// </summary>
public sealed class GetAvailabilityNow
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
    public GetAvailabilityNow(IRoomRepository rooms, IBookingRepository bookings, IRoomEventRepository roomEvents, IUserRepository users, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _bookings = bookings;
        _roomEvents = roomEvents;
        _users = users;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Laskee jokaisen pelipisteen tilanteen hetkellä nyt.
    /// </summary>
    /// <param name="query">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pelipisteet tunnuksen mukaan.</returns>
    public async Task<Result<IReadOnlyList<StationNow>>> Execute(GetAvailabilityNowQuery query, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.Now();
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        (DateTimeOffset Opens, DateTimeOffset Closes)? period = room.OpenPeriod(room.LocalDate(now));
        bool open = period is not null && now >= period.Value.Opens && now < period.Value.Closes;
        DateTimeOffset until = period?.Closes ?? now;

        IReadOnlyList<GamingStation> stations = await _rooms.ListStationsAsync(cancellationToken);
        List<Booking> bookings = [];
        List<RoomEvent> roomEvents = [];
        if (open)
        {
            bookings = (await _bookings.FindActiveOverlappingAsync(now, until, cancellationToken)).Where(b => b.IsActive(now)).ToList();
            roomEvents = (await _roomEvents.FindActiveOverlappingAsync(now, until, cancellationToken)).Where(e => e.IsActive).ToList();
        }

        IReadOnlyDictionary<Guid, string?> names = await NamesAsync(bookings, now, cancellationToken);
        RoomEvent? currentEvent = roomEvents.FirstOrDefault(e => e.Slot.Contains(now));

        List<StationNow> result = [];
        foreach (GamingStation station in stations)
        {
            // PS5 käyttää aina TV:tä, joten TV-tilan Switch-varaus varaa myös sen (sääntö 17).
            bool needsTv = station.UsesSharedTv(null);
            List<Booking> blocking = bookings
                .Where(b => b.StationCode == station.Code || (needsTv && b.UsesSharedTv))
                .OrderBy(b => b.Slot.Start)
                .ToList();
            Booking? current = blocking.FirstOrDefault(b => b.Slot.Contains(now));

            if (!open || station.Status != StationStatus.InUse)
            {
                result.Add(new StationNow(station.Code, station.Platform, station.Status, false, null, null, null, null));
            }
            else if (currentEvent is not null)
            {
                result.Add(new StationNow(station.Code, station.Platform, station.Status, false, null, currentEvent.Slot.End, null, currentEvent.Name));
            }
            else if (current is not null)
            {
                string? name = current.StationCode == station.Code && names.TryGetValue(current.UserId, out string? n) ? n : null;
                result.Add(new StationNow(station.Code, station.Platform, station.Status, false, null, current.Slot.End, name, null));
            }
            else
            {
                DateTimeOffset freeUntil = blocking.Select(b => b.Slot.Start)
                    .Concat(roomEvents.Select(e => e.Slot.Start))
                    .Where(start => start > now)
                    .Append(until)
                    .Min();
                result.Add(new StationNow(station.Code, station.Platform, station.Status, true, freeUntil, null, null, null));
            }
        }

        return Result<IReadOnlyList<StationNow>>.Ok(result);
    }

    private async Task<IReadOnlyDictionary<Guid, string?>> NamesAsync(List<Booking> bookings, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Sääntö 25: kirjautumaton ei näe yhtään nimeä, joten nimiä ei edes haeta.
        if (!Permissions.SeesNames(_currentUser))
        {
            return new Dictionary<Guid, string?>();
        }

        Guid[] ids = bookings.Where(b => b.Slot.Contains(now)).Select(b => b.UserId).Distinct().ToArray();
        return await _users.FindDisplayNamesAsync(ids, cancellationToken);
    }
}
