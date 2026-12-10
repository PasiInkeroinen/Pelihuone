using Pelihuone.Application.Shared;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Events;

/// <summary>
/// Listaa tulevat tapahtumat (spec 002 kriteeri 25). Kuka tahansa näkee tapahtumat; järjestäjän nimi vain kirjautuneelle (sääntö 25).
/// </summary>
public sealed class ListRoomEvents
{
    private const int MaxPageSize = 100;

    private readonly IRoomRepository _rooms;
    private readonly IRoomEventRepository _roomEvents;
    private readonly IUserRepository _users;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone päivän rajoja varten.</param>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="users">Käyttäjät järjestäjän nimeä varten.</param>
    /// <param name="clock">Kello sallittuja toimintoja varten (ADR 0010).</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public ListRoomEvents(IRoomRepository rooms, IRoomEventRepository roomEvents, IUserRepository users, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _roomEvents = roomEvents;
        _users = users;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Listaa tapahtumat, jotka päättyvät annetun päivän alun jälkeen.
    /// </summary>
    /// <param name="query">Alkupäivä ja sivu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Sivu tapahtumia tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public async Task<Result<Page<RoomEventView>>> Execute(ListRoomEventsQuery query, CancellationToken cancellationToken)
    {
        // Sivun enimmäiskoko on rajapinnan sopimus (rajapinta.md, Paginaatio), ei varausasetus.
        if (query.PageNumber < 1 || query.PageSize < 1 || query.PageSize > MaxPageSize)
        {
            return Result<Page<RoomEventView>>.Fail(new RuleViolation(RuleCodes.InvalidValue, $"Sivu alkaa 1:stä ja sen koko on 1–{MaxPageSize}."));
        }

        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        (DateTimeOffset from, DateTimeOffset _) = room.DayBounds(query.From);
        (IReadOnlyList<RoomEvent> items, int total) = await _roomEvents.ListActiveFromAsync(from, (query.PageNumber - 1) * query.PageSize, query.PageSize, cancellationToken);

        IReadOnlyDictionary<Guid, string?> names = Permissions.SeesNames(_currentUser)
            ? await _users.FindDisplayNamesAsync(items.Select(e => e.OrganizerId).Distinct().ToArray(), cancellationToken)
            : new Dictionary<Guid, string?>();
        DateTimeOffset now = _clock.Now();
        List<RoomEventView> views = items
            .Select(e => RoomEventView.From(e, names.TryGetValue(e.OrganizerId, out string? name) ? name : null, _currentUser.Role, now))
            .ToList();

        return Result<Page<RoomEventView>>.Ok(new Page<RoomEventView>(views, query.PageNumber, query.PageSize, total));
    }
}
