using Pelihuone.Application.Shared;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Events;

/// <summary>
/// Lue yksi tapahtuma. Kuka tahansa näkee tapahtuman; järjestäjän nimi vain kirjautuneelle (sääntö 25).
/// </summary>
public sealed class GetRoomEvent
{
    private readonly IRoomEventRepository _roomEvents;
    private readonly IUserRepository _users;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="users">Käyttäjät järjestäjän nimeä varten.</param>
    /// <param name="clock">Kello sallittuja toimintoja varten (ADR 0010).</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public GetRoomEvent(IRoomEventRepository roomEvents, IUserRepository users, IClock clock, ICurrentUser currentUser)
    {
        _roomEvents = roomEvents;
        _users = users;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lukee tapahtuman. Peruttu tapahtuma ei löydy.
    /// </summary>
    /// <param name="query">Tapahtuman tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tapahtuma tai sääntövirhe <c>ei-loydy</c>.</returns>
    public async Task<Result<RoomEventView>> Execute(GetRoomEventQuery query, CancellationToken cancellationToken)
    {
        RoomEvent? roomEvent = await _roomEvents.FindByIdAsync(query.RoomEventId, cancellationToken);
        if (roomEvent is null || !roomEvent.IsActive)
        {
            return Result<RoomEventView>.Fail(Permissions.NotFound("Tapahtumaa ei ole."));
        }

        User? organizer = Permissions.SeesNames(_currentUser) ? await _users.FindByIdAsync(roomEvent.OrganizerId, cancellationToken) : null;
        return Result<RoomEventView>.Ok(RoomEventView.From(roomEvent, organizer?.DisplayName, _currentUser.Role, _clock.Now()));
    }
}
