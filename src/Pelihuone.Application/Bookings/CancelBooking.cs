using Pelihuone.Application.Notifications;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Peru varaus (spec 004; spec 001 kriteeri 37). Toteuttaa säännöt 20 ja 21; sääntö 9 on <see cref="Booking.Cancel"/>-metodissa.
/// </summary>
public sealed class CancelBooking
{
    private readonly IBookingRepository _bookings;
    private readonly IUserRepository _users;
    private readonly IRoomRepository _rooms;
    private readonly NotificationOutbox _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Pelihuone (aikavyöhyke ilmoitukseen).</param>
    /// <param name="outbox">Ilmoitusjono (sääntö 27).</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public CancelBooking(IBookingRepository bookings, IUserRepository users, IRoomRepository rooms, NotificationOutbox outbox, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _bookings = bookings;
        _users = users;
        _rooms = rooms;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Peruu varauksen. Opiskelija peruu vain omansa, admin kenen tahansa; kumpikin vain ennen alkua.
    /// </summary>
    /// <param name="command">Varauksen tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Peruttu varaus tai sääntövirhe.</returns>
    public Task<Result<BookingView>> Execute(CancelBookingCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<BookingView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(() => CancelAsync(userId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<BookingView>> CancelAsync(Guid userId, CancelBookingCommand command, CancellationToken cancellationToken)
    {
        Booking? booking = await _bookings.FindByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingView>.Fail(Permissions.NotFound("Varausta ei ole."));
        }

        // Sääntö 21: opiskelija hallitsee vain omia varauksiaan.
        bool own = booking.UserId == userId;
        if (!own && _currentUser.Role != Role.Admin)
        {
            return Result<BookingView>.Fail(Permissions.Forbidden("Voit perua vain omia varauksiasi."));
        }

        DateTimeOffset now = _clock.Now();
        Result cancelled = booking.Cancel(userId, own ? CancellationReason.Booker : CancellationReason.Admin, now);
        if (cancelled.IsFailure)
        {
            return Result<BookingView>.Fail(cancelled.Violation);
        }

        if (!own)
        {
            GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
            await _outbox.BookingCancelledByAdminAsync(booking, userId, room, now, cancellationToken);
        }

        User? booker = await _users.FindByIdAsync(booking.UserId, cancellationToken);
        return Result<BookingView>.Ok(BookingView.From(booking, booker?.DisplayName, now));
    }
}
