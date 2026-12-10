using Pelihuone.Application.Events;
using Pelihuone.Application.Notifications;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Estä käyttäjä (spec 008 kriteerit 16–18, 20, 21). Toteuttaa säännön 19: esto peruu eston ajalle osuvat alkamattomat varaukset
/// syyllä <see cref="CancellationReason.Suspension"/>; alkanut varaus pysyy (sääntö 9). Sääntö 20: vain admin.
/// </summary>
public sealed class Suspend
{
    private readonly IUserRepository _users;
    private readonly IBookingRepository _bookings;
    private readonly ISuspensionRepository _suspensions;
    private readonly IRoomRepository _rooms;
    private readonly NotificationOutbox _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="suspensions">Estot.</param>
    /// <param name="rooms">Pelihuone (aikavyöhyke ilmoitukseen).</param>
    /// <param name="outbox">Ilmoitusjono (sääntö 27).</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public Suspend(
        IUserRepository users,
        IBookingRepository bookings,
        ISuspensionRepository suspensions,
        IRoomRepository rooms,
        NotificationOutbox outbox,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser)
    {
        _users = users;
        _bookings = bookings;
        _suspensions = suspensions;
        _rooms = rooms;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa eston ja peruu sen ajalle osuvat alkamattomat varaukset.
    /// </summary>
    /// <param name="command">Käyttäjä, aikaväli ja syy.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Esto ja perutut varaukset tai sääntövirhe.</returns>
    public Task<Result<SuspensionView>> Execute(SuspendCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<SuspensionView>.Fail(adminId.Violation));
        }

        return _unitOfWork.RunAsync(() => SuspendAsync(adminId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<SuspensionView>> SuspendAsync(Guid adminId, SuspendCommand command, CancellationToken cancellationToken)
    {
        if (await _users.FindByIdAsync(command.UserId, cancellationToken) is null)
        {
            return Result<SuspensionView>.Fail(Permissions.NotFound("Käyttäjää ei ole."));
        }

        DateTimeOffset now = _clock.Now();
        Result<Suspension> suspension = Suspension.Create(command.UserId, command.Start, command.End, command.Reason, adminId, now);
        if (suspension.IsFailure)
        {
            return Result<SuspensionView>.Fail(suspension.Violation);
        }

        List<CancelledBooking> cancelled = [];
        IReadOnlyList<Booking> affected = await _bookings.FindActiveForUserAsync(command.UserId, suspension.Value.Start, suspension.Value.End, cancellationToken);
        foreach (Booking booking in affected.Where(b => b.IsActive(now) && !b.Slot.HasStartedAt(now)).OrderBy(b => b.Slot.Start))
        {
            booking.Cancel(adminId, CancellationReason.Suspension, now);
            cancelled.Add(new CancelledBooking(booking.Id, booking.StationCode, booking.Slot.Start, booking.Slot.End, booking.UserId));
        }

        _suspensions.Add(suspension.Value);
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        await _outbox.SuspendedAsync(suspension.Value, cancelled, room, now, cancellationToken);
        return Result<SuspensionView>.Ok(SuspensionView.From(suspension.Value, cancelled));
    }
}
