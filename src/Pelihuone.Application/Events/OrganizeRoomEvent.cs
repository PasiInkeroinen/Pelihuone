using Pelihuone.Application.Notifications;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Events;

/// <summary>
/// Järjestä tapahtuma (spec 002). Toteuttaa säännöt 18 ja 20; sääntö 13 on <see cref="RoomEvent.Create"/>-metodissa.
/// Tapahtuma ja sen perumat varaukset tallennetaan samassa yksikössä.
/// </summary>
public sealed class OrganizeRoomEvent
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IRoomEventRepository _roomEvents;
    private readonly IUserRepository _users;
    private readonly NotificationOutbox _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone.</param>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="outbox">Ilmoitusjono (sääntö 27).</param>
    /// <param name="users">Käyttäjät järjestäjän nimeä varten.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public OrganizeRoomEvent(IRoomRepository rooms, IBookingRepository bookings, IRoomEventRepository roomEvents, IUserRepository users, NotificationOutbox outbox, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _bookings = bookings;
        _roomEvents = roomEvents;
        _users = users;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Järjestää tapahtuman ja peruu sen ajalle osuvat alkamattomat varaukset.
    /// </summary>
    /// <param name="command">Nimi, kuvaus ja aikaväli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tapahtuma ja perutut varaukset tai ensimmäisen hylkäävän säännön virhe.</returns>
    public Task<Result<OrganizedRoomEvent>> Execute(OrganizeRoomEventCommand command, CancellationToken cancellationToken)
    {
        // Sääntö 20: vain admin järjestää tapahtuman.
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<OrganizedRoomEvent>.Fail(adminId.Violation));
        }

        return _unitOfWork.RunAsync(() => OrganizeAsync(adminId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<OrganizedRoomEvent>> OrganizeAsync(Guid adminId, OrganizeRoomEventCommand command, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.Now();
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);

        Result<TimeSlot> slot = TimeSlot.Create(command.Start, command.End, room.Policy.TimeUnit);
        if (slot.IsFailure)
        {
            return Result<OrganizedRoomEvent>.Fail(slot.Violation);
        }

        Result<RoomEvent> roomEvent = RoomEvent.Create(command.Name, command.Description, slot.Value, adminId, room, now);
        if (roomEvent.IsFailure)
        {
            return Result<OrganizedRoomEvent>.Fail(roomEvent.Violation);
        }

        // Sääntö 18: tapahtumat eivät ole päällekkäin keskenään.
        IReadOnlyList<RoomEvent> overlappingEvents = await _roomEvents.FindActiveOverlappingAsync(slot.Value.Start, slot.Value.End, cancellationToken);
        RoomEvent? overlappingEvent = overlappingEvents.FirstOrDefault(e => e.IsActive && e.Slot.Overlaps(slot.Value));
        if (overlappingEvent is not null)
        {
            return Result<OrganizedRoomEvent>.Fail(new RuleViolation(
                RuleCodes.OverlappingRoomEvent,
                $"Samalle ajalle on jo tapahtuma \"{overlappingEvent.Name}\".",
                new Dictionary<string, string>
                {
                    ["tapahtuma"] = overlappingEvent.Name,
                    ["alku"] = DetailFormat.Instant(overlappingEvent.Slot.Start),
                    ["loppu"] = DetailFormat.Instant(overlappingEvent.Slot.End),
                }));
        }

        IReadOnlyList<Booking> overlappingBookings = await _bookings.FindActiveOverlappingAsync(slot.Value.Start, slot.Value.End, cancellationToken);
        List<Booking> affected = overlappingBookings
            .Where(b => b.IsActive(now) && b.Slot.Overlaps(slot.Value))
            .OrderBy(b => b.Slot.Start)
            .ThenBy(b => b.StationCode, StringComparer.Ordinal)
            .ToList();

        // Sääntö 18: alkanutta varausta ei voi perua (sääntö 9), joten tapahtuma hylätään kokonaan ennen yhtäkään perumista.
        Booking? started = affected.FirstOrDefault(b => b.Slot.HasStartedAt(now));
        if (started is not null)
        {
            return Result<OrganizedRoomEvent>.Fail(new RuleViolation(
                RuleCodes.StartedBookingDuringRoomEvent,
                $"Tapahtuman ajalle osuu jo alkanut varaus pisteellä {started.StationCode}.",
                new Dictionary<string, string>
                {
                    ["pelipiste"] = started.StationCode,
                    ["alku"] = DetailFormat.Instant(started.Slot.Start),
                    ["loppu"] = DetailFormat.Instant(started.Slot.End),
                }));
        }

        List<CancelledBooking> cancelled = [];
        foreach (Booking booking in affected)
        {
            Result result = booking.Cancel(adminId, CancellationReason.RoomEvent, now);
            if (result.IsFailure)
            {
                return Result<OrganizedRoomEvent>.Fail(result.Violation);
            }

            cancelled.Add(new CancelledBooking(booking.Id, booking.StationCode, booking.Slot.Start, booking.Slot.End, booking.UserId));
        }

        _roomEvents.Add(roomEvent.Value);
        await _outbox.RoomEventOrganizedAsync(roomEvent.Value, cancelled, room, now, cancellationToken);
        User? organizer = await _users.FindByIdAsync(adminId, cancellationToken);
        return Result<OrganizedRoomEvent>.Ok(new OrganizedRoomEvent(RoomEventView.From(roomEvent.Value, organizer?.DisplayName, _currentUser.Role, now), cancelled));
    }
}
