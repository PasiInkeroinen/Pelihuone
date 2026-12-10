using Pelihuone.Application.Notifications;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Events;

/// <summary>
/// Peru tapahtuma (spec 002 kriteerit 21–24). Toteuttaa säännön 20; sääntö 13 on <see cref="RoomEvent.Cancel"/>-metodissa.
/// Tapahtuman perumat varaukset eivät palaa voimaan.
/// </summary>
public sealed class CancelRoomEvent
{
    private readonly IRoomEventRepository _roomEvents;
    private readonly IRoomRepository _rooms;
    private readonly NotificationOutbox _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="rooms">Pelihuone (aikavyöhyke ilmoitukseen).</param>
    /// <param name="outbox">Ilmoitusjono (sääntö 27).</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public CancelRoomEvent(IRoomEventRepository roomEvents, IRoomRepository rooms, NotificationOutbox outbox, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _roomEvents = roomEvents;
        _rooms = rooms;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Peruu tapahtuman ennen sen alkua.
    /// </summary>
    /// <param name="command">Tapahtuman tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Perutun tapahtuman tunniste tai sääntövirhe.</returns>
    public Task<Result<Guid>> Execute(CancelRoomEventCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(adminId);
        }

        return _unitOfWork.RunAsync(() => CancelAsync(adminId.Value, command, cancellationToken), cancellationToken);
    }

    private async Task<Result<Guid>> CancelAsync(Guid adminId, CancelRoomEventCommand command, CancellationToken cancellationToken)
    {
        RoomEvent? roomEvent = await _roomEvents.FindByIdAsync(command.RoomEventId, cancellationToken);
        if (roomEvent is null)
        {
            return Result<Guid>.Fail(Permissions.NotFound("Tapahtumaa ei ole."));
        }

        DateTimeOffset now = _clock.Now();
        Result cancelled = roomEvent.Cancel(adminId, now);
        if (cancelled.IsFailure)
        {
            return Result<Guid>.Fail(cancelled.Violation);
        }

        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        await _outbox.RoomEventCancelledAsync(roomEvent, adminId, room, now, cancellationToken);
        return Result<Guid>.Ok(roomEvent.Id);
    }
}
