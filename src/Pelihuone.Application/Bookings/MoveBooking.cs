using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Siirrä varaus (spec 004 kriteerit 1–7, 12, 13, 19). Toteuttaa säännöt 12 (vain ennen alkua), 14–17 ja 19 (<see cref="BookingRules"/>)
/// sekä 21 (oma tai admin). Uusi muoto tarkistetaan kokonaan ennen kuin varausta muutetaan.
/// </summary>
public sealed class MoveBooking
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
    public MoveBooking(IRoomRepository rooms, IBookingRepository bookings, IRoomEventRepository roomEvents, IUserRepository users, ISuspensionRepository suspensions, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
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
    /// Siirtää varauksen toiseen aikaan tai pisteeseen.
    /// </summary>
    /// <param name="command">Varaus ja uudet arvot.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Siirretty varaus tai ensimmäisen hylkäävän säännön virhe.</returns>
    public Task<Result<BookingView>> Execute(MoveBookingCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<BookingView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(() => MoveAsync(userId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<BookingView>> MoveAsync(Guid userId, MoveBookingCommand command, CancellationToken cancellationToken)
    {
        Result<Booking> found = await BookingAccess.FindChangeableAsync(_bookings, command.BookingId, userId, _currentUser.Role, cancellationToken);
        if (found.IsFailure)
        {
            return Result<BookingView>.Fail(found.Violation);
        }

        Booking booking = found.Value;
        DateTimeOffset now = _clock.Now();

        // Sääntö 12 ensin: alkanutta ei muuteta, vaikka uusi aika olisi muuten virheellinen.
        Result changeable = booking.CanChange(now);
        if (changeable.IsFailure)
        {
            return Result<BookingView>.Fail(changeable.Violation);
        }

        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        string stationCode = command.StationCode ?? booking.StationCode;
        GamingStation? station = await _rooms.FindStationAsync(stationCode, cancellationToken);
        if (station is null || station.Status == StationStatus.Removed)
        {
            return Result<BookingView>.Fail(Permissions.NotFound($"Pelipistettä {stationCode} ei ole."));
        }

        Result<TimeSlot> slot = TimeSlot.Create(command.Start ?? booking.Slot.Start, command.End ?? booking.Slot.End, room.Policy.TimeUnit);
        if (slot.IsFailure)
        {
            return Result<BookingView>.Fail(slot.Violation);
        }

        SwitchMode? mode = command.Mode ?? (station.Code == booking.StationCode ? booking.Mode : null);

        // Ehdokas tarkistaa säännöt 2–7 muuttamatta varausta; varaus muutetaan vasta, kun kaikki säännöt hyväksyvät.
        Result<Booking> candidate = Booking.Create(booking.UserId, station, slot.Value, mode, room, now);
        if (candidate.IsFailure)
        {
            return Result<BookingView>.Fail(candidate.Violation);
        }

        Result rules = await _rules.CheckAsync(candidate.Value, booking.Id, room, now, cancellationToken);
        if (rules.IsFailure)
        {
            return Result<BookingView>.Fail(rules.Violation);
        }

        Result moved = booking.Move(station, slot.Value, mode, room, now);
        if (moved.IsFailure)
        {
            return Result<BookingView>.Fail(moved.Violation);
        }

        User? booker = await _users.FindByIdAsync(booking.UserId, cancellationToken);
        return Result<BookingView>.Ok(BookingView.From(booking, booker?.DisplayName, now));
    }
}
