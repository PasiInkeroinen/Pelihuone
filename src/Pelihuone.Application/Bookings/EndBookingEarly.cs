using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Lopeta varaus etuajassa (spec 003). Toteuttaa säännöt 11 (vain käynnissä oleva, loppu aikayksikön rajalle ylöspäin),
/// 20 (kirjautunut) ja 21 (opiskelija vain omansa, admin kenen tahansa).
/// </summary>
public sealed class EndBookingEarly
{
    private readonly IBookingRepository _bookings;
    private readonly IRoomRepository _rooms;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="rooms">Pelihuone (aikayksikkö).</param>
    /// <param name="users">Käyttäjät (varaajan näyttönimi).</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public EndBookingEarly(IBookingRepository bookings, IRoomRepository rooms, IUserRepository users, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _bookings = bookings;
        _rooms = rooms;
        _users = users;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lopettaa varauksen nyt.
    /// </summary>
    /// <param name="command">Varauksen tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Lyhennetty varaus tai sääntövirhe.</returns>
    public Task<Result<BookingView>> Execute(EndBookingEarlyCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<BookingView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            Result<Booking> booking = await BookingAccess.FindChangeableAsync(_bookings, command.BookingId, userId.Value, _currentUser.Role, cancellationToken);
            if (booking.IsFailure)
            {
                return Result<BookingView>.Fail(booking.Violation);
            }

            GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
            DateTimeOffset now = _clock.Now();
            Result ended = booking.Value.EndEarly(userId.Value, now, room.Policy);
            if (ended.IsFailure)
            {
                return Result<BookingView>.Fail(ended.Violation);
            }

            User? booker = await _users.FindByIdAsync(booking.Value.UserId, cancellationToken);
            return Result<BookingView>.Ok(BookingView.From(booking.Value, booker?.DisplayName, now));
        }, cancellationToken);
    }
}
