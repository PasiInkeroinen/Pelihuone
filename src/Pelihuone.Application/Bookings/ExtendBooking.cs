using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pidennä varaus (spec 004 kriteerit 8–11). Toteuttaa säännöt 12 (vain ennen alkua, tilaus X17), 14–17 ja 19 (<see cref="BookingRules"/>)
/// sekä 21.
/// </summary>
public sealed class ExtendBooking
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly BookingRules _rules;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone ja pelipisteet.</param>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="suspensions">Estot.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public ExtendBooking(IRoomRepository rooms, IBookingRepository bookings, IRoomEventRepository roomEvents, IUserRepository users, ISuspensionRepository suspensions, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _bookings = bookings;
        _users = users;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
        _rules = new BookingRules(bookings, roomEvents, suspensions);
    }

    /// <summary>
    /// Pidentää varauksen uuteen loppuhetkeen.
    /// </summary>
    /// <param name="command">Varaus ja uusi loppu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pidennetty varaus tai ensimmäisen hylkäävän säännön virhe.</returns>
    public Task<Result<BookingView>> Execute(ExtendBookingCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<BookingView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(() => ExtendAsync(userId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<BookingView>> ExtendAsync(Guid userId, ExtendBookingCommand command, CancellationToken cancellationToken)
    {
        Result<Booking> found = await BookingAccess.FindChangeableAsync(_bookings, command.BookingId, userId, _currentUser.Role, cancellationToken);
        if (found.IsFailure)
        {
            return Result<BookingView>.Fail(found.Violation);
        }

        Booking booking = found.Value;
        DateTimeOffset now = _clock.Now();
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);

        Result<TimeSlot> slot = booking.ExtendedSlot(command.NewEnd, room.Policy.TimeUnit, now);
        if (slot.IsFailure)
        {
            return Result<BookingView>.Fail(slot.Violation);
        }

        GamingStation? station = await _rooms.FindStationAsync(booking.StationCode, cancellationToken);
        if (station is null)
        {
            return Result<BookingView>.Fail(Permissions.NotFound($"Pelipistettä {booking.StationCode} ei ole."));
        }

        Result<Booking> candidate = Booking.Create(booking.UserId, station, slot.Value, booking.Mode, room, now);
        if (candidate.IsFailure)
        {
            return Result<BookingView>.Fail(candidate.Violation);
        }

        Result rules = await _rules.CheckAsync(candidate.Value, booking.Id, room, now, cancellationToken);
        if (rules.IsFailure)
        {
            return Result<BookingView>.Fail(rules.Violation);
        }

        Result extended = booking.Extend(station, command.NewEnd, room, now);
        if (extended.IsFailure)
        {
            return Result<BookingView>.Fail(extended.Violation);
        }

        User? booker = await _users.FindByIdAsync(booking.UserId, cancellationToken);
        return Result<BookingView>.Ok(BookingView.From(booking, booker?.DisplayName, now));
    }
}
