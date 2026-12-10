using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;
using System.Globalization;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Varaa pelipiste (spec 001). Säännöt 1–7 ovat Domainissa; tämä use case toteuttaa säännöt 14, 15, 16, 17, 19 (<see cref="BookingRules"/>),
/// 20 ja 24 samassa yksikössä tallennuksen kanssa (ADR 0002).
/// </summary>
public sealed class BookStation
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
    public BookStation(IRoomRepository rooms, IBookingRepository bookings, IRoomEventRepository roomEvents, IUserRepository users, ISuspensionRepository suspensions, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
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
    /// Varaa pelipisteen pyynnön tekijälle.
    /// </summary>
    /// <param name="command">Piste, aikaväli ja käyttötapa.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Uusi varaus tai ensimmäisen hylkäävän säännön virhe.</returns>
    public Task<Result<BookingView>> Execute(BookStationCommand command, CancellationToken cancellationToken)
    {
        // Sääntö 20: vain kirjautunut varaa.
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<BookingView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(() => BookAsync(userId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<BookingView>> BookAsync(Guid userId, BookStationCommand command, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.Now();
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        GamingStation? station = await _rooms.FindStationAsync(command.StationCode, cancellationToken);
        if (station is null || station.Status == StationStatus.Removed)
        {
            return Fail(Permissions.NotFound($"Pelipistettä {command.StationCode} ei ole."));
        }

        // Säännöt 1–7 ovat aikavälin, pelihuoneen, pisteen ja varauksen omaa dataa (kielto 2).
        Result<TimeSlot> slot = TimeSlot.Create(command.Start, command.End, room.Policy.TimeUnit);
        if (slot.IsFailure)
        {
            return Fail(slot.Violation);
        }

        Result<Booking> booking = Booking.Create(userId, station, slot.Value, command.Mode, room, now);
        if (booking.IsFailure)
        {
            return Fail(booking.Violation);
        }

        Result rules = await _rules.CheckAsync(booking.Value, null, room, now, cancellationToken);
        if (rules.IsFailure)
        {
            return Fail(rules.Violation);
        }

        User? user = await _users.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Fail(new RuleViolation(RuleCodes.AuthenticationRequired, "Kirjaudu sisään."));
        }

        Result ready = await CheckReadyToBookAsync(user, cancellationToken);
        if (ready.IsFailure)
        {
            return Fail(ready.Violation);
        }

        _bookings.Add(booking.Value);
        return Result<BookingView>.Ok(BookingView.From(booking.Value, user.DisplayName, now));
    }

    private async Task<Result> CheckReadyToBookAsync(User user, CancellationToken cancellationToken)
    {
        // Sääntö 24: näyttönimi ja voimassa olevien sääntöjen hyväksyntä ennen varaamista.
        if (user.DisplayName is null)
        {
            return Result.Fail(new RuleViolation(RuleCodes.DisplayNameMissing, "Aseta näyttönimi ennen varaamista."));
        }

        RoomGuidelines? guidelines = await _rooms.FindCurrentGuidelinesAsync(cancellationToken);
        if (guidelines is not null && !user.HasAcceptedGuidelines(guidelines.Version))
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.GuidelinesNotAccepted,
                "Hyväksy pelihuoneen säännöt ennen varaamista.",
                new Dictionary<string, string> { ["versio"] = guidelines.Version.ToString(CultureInfo.InvariantCulture) }));
        }

        return Result.Ok();
    }

    private static Result<BookingView> Fail(RuleViolation violation) => Result<BookingView>.Fail(violation);
}
