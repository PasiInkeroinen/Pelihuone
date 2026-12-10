using Pelihuone.Application.Access;
using Pelihuone.Application.Auth;
using Pelihuone.Application.Availability;
using Pelihuone.Application.Bookings;
using Pelihuone.Application.Content;
using Pelihuone.Application.Events;
using Pelihuone.Application.Notifications;
using Pelihuone.Application.Rooms;
using Pelihuone.Application.Statistics;
using Pelihuone.Application.Tests.Fakes;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Yhden pyynnön use caset: oma yksikkö ja tekijä, yhteinen tila ja kello (kuten scoped-elinkaari API:ssa).
/// </summary>
internal sealed class TestScope
{
    private readonly TestWorld _world;
    private readonly FakeCurrentUser _currentUser;
    private readonly InMemoryBookingRepository _bookings;
    private readonly InMemoryRoomRepository _rooms;
    private readonly InMemoryRoomEventRepository _roomEvents;
    private readonly InMemoryUserRepository _users;
    private readonly InMemorySuspensionRepository _suspensions;
    private readonly InMemoryLoginCodeRepository _loginCodes;
    private readonly InMemorySessionRepository _sessions;
    private readonly InMemoryNotificationRepository _notifications;
    private readonly InMemoryCatalogRepository _catalog;

    /// <summary>
    /// Luo pyynnön.
    /// </summary>
    /// <param name="world">Testimaailma.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    internal TestScope(TestWorld world, FakeCurrentUser currentUser)
    {
        _world = world;
        _currentUser = currentUser;
        UnitOfWork = new InMemoryUnitOfWork(world.Database);
        _bookings = new InMemoryBookingRepository(world.Database, UnitOfWork);
        _rooms = new InMemoryRoomRepository(world.Database, UnitOfWork);
        _roomEvents = new InMemoryRoomEventRepository(world.Database, UnitOfWork);
        _users = new InMemoryUserRepository(world.Database, UnitOfWork);
        _suspensions = new InMemorySuspensionRepository(world.Database, UnitOfWork);
        _loginCodes = new InMemoryLoginCodeRepository(world.Database, UnitOfWork);
        _sessions = new InMemorySessionRepository(world.Database, UnitOfWork);
        _notifications = new InMemoryNotificationRepository(world.Database, UnitOfWork);
        _catalog = new InMemoryCatalogRepository(world.Database, UnitOfWork);
    }

    /// <summary>Siirrä varaus.</summary>
    internal MoveBooking MoveBooking => new(_rooms, _bookings, _roomEvents, _users, _suspensions, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Pidennä varaus.</summary>
    internal ExtendBooking ExtendBooking => new(_rooms, _bookings, _roomEvents, _users, _suspensions, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Omat varaukset.</summary>
    internal ListOwnBookings ListOwnBookings => new(_bookings, _users, _world.Clock, _currentUser);

    /// <summary>Lisää pelipiste.</summary>
    internal AddStation AddStation => new(_rooms, UnitOfWork, _currentUser);

    /// <summary>Poista pelipiste.</summary>
    internal RemoveStation RemoveStation => new(_rooms, _bookings, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Estä käyttäjä.</summary>
    internal Suspend Suspend => new(_users, _bookings, _suspensions, _rooms, Outbox, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Anna rooli.</summary>
    internal AssignRole AssignRole => new(_users, _rooms, UnitOfWork, _currentUser);

    /// <summary>Hae käyttäjiä.</summary>
    internal FindUsers FindUsers => new(_users, _suspensions, _world.Clock, _currentUser);

    /// <summary>Poista esto.</summary>
    internal LiftSuspension LiftSuspension => new(_suspensions, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Listaa estot.</summary>
    internal ListSuspensions ListSuspensions => new(_suspensions, _users, _world.Clock, _currentUser);

    /// <summary>Pyydä kirjautumiskoodi.</summary>
    internal RequestLoginCode RequestLoginCode => new(_loginCodes, _world.Hasher, _world.Mail, _world.Settings, UnitOfWork, _world.Clock);

    /// <summary>Kirjaudu koodilla.</summary>
    internal LoginWithCode LoginWithCode => new(_loginCodes, _users, _sessions, _world.Hasher, _world.Settings, UnitOfWork, _world.Clock);

    /// <summary>Tunnista istunto.</summary>
    internal AuthenticateSession AuthenticateSession => new(_sessions, _users, _world.Hasher, _world.Settings, UnitOfWork, _world.Clock);

    /// <summary>Kirjaudu ulos.</summary>
    internal Logout Logout => new(_sessions, _world.Hasher, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Lue oma tili.</summary>
    internal GetOwnAccount GetOwnAccount => new(_users, _rooms, _currentUser);

    /// <summary>Aseta näyttönimi.</summary>
    internal SetDisplayName SetDisplayName => new(_users, _rooms, UnitOfWork, _currentUser);

    /// <summary>Hyväksy säännöt.</summary>
    internal AcceptGuidelines AcceptGuidelines => new(_users, _rooms, UnitOfWork, _currentUser);

    /// <summary>
    /// Pyytää koodin lyhyesti kirjoitettuna.
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <returns>Tulos.</returns>
    internal Task<Result<LoginCodeRequested>> RequestCode(string email) =>
        RequestLoginCode.Execute(new RequestLoginCodeCommand(email), CancellationToken.None);

    /// <summary>
    /// Kirjautuu lyhyesti kirjoitettuna.
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <param name="code">Koodi.</param>
    /// <returns>Tulos.</returns>
    internal Task<Result<LoggedIn>> Login(string email, string code) =>
        LoginWithCode.Execute(new LoginWithCodeCommand(email, code), CancellationToken.None);

    /// <summary>Kirjautuu testikäyttäjänä (spec 015).</summary>
    /// <param name="accounts">Käytössä olevat testikäyttäjät.</param>
    /// <param name="key">Tunnus.</param>
    /// <returns>Istunto tai sääntövirhe.</returns>
    internal Task<Result<LoggedIn>> SignInAsTestAccount(TestAccounts accounts, string key) =>
        new SignInAsTestAccount(accounts, _users, _rooms, _sessions, _world.Hasher, UnitOfWork, _world.Clock)
            .Execute(new SignInAsTestAccountCommand(key), CancellationToken.None);

    /// <summary>Pyynnön yksikkö.</summary>
    internal InMemoryUnitOfWork UnitOfWork { get; }

    /// <summary>Varaa pelipiste.</summary>
    internal BookStation BookStation => new(_rooms, _bookings, _roomEvents, _users, _suspensions, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Peru varaus.</summary>
    internal CancelBooking CancelBooking => new(_bookings, _users, _rooms, Outbox, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Lopeta varaus etuajassa.</summary>
    internal EndBookingEarly EndBookingEarly => new(_bookings, _rooms, _users, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Lue varaus.</summary>
    internal GetBooking GetBooking => new(_bookings, _users, _world.Clock, _currentUser);

    /// <summary>Käytetty aika.</summary>
    internal GetUsedTime GetUsedTime => new(_rooms, _bookings, _world.Clock, _currentUser);

    /// <summary>Saatavuus nyt.</summary>
    internal GetAvailabilityNow GetAvailabilityNow => new(_rooms, _bookings, _roomEvents, _users, _world.Clock, _currentUser);

    /// <summary>Saatavuus päivälle.</summary>
    internal GetAvailabilityForDay GetAvailabilityForDay => new(_rooms, _bookings, _roomEvents, _users, _world.Clock, _currentUser);

    /// <summary>Järjestä tapahtuma.</summary>
    internal OrganizeRoomEvent OrganizeRoomEvent => new(_rooms, _bookings, _roomEvents, _users, Outbox, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Peru tapahtuma.</summary>
    internal CancelRoomEvent CancelRoomEvent => new(_roomEvents, _rooms, Outbox, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Lataa kuva.</summary>
    internal UploadImage UploadImage => new(_catalog, _world.Settings, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Poista kuva.</summary>
    internal RemoveImage RemoveImage => new(_catalog, UnitOfWork, _currentUser);

    /// <summary>Hae kuva.</summary>
    internal GetImage GetImage => new(_catalog);

    /// <summary>Laske käyttöaste.</summary>
    internal GetUsage GetUsage => new(_rooms, _bookings, _roomEvents, _world.Settings, _world.Clock, _currentUser);

    /// <summary>Ilmoitusjonon täyttö (sääntö 27).</summary>
    internal NotificationOutbox Outbox => new(_notifications, _users);

    /// <summary>Lähetä jono.</summary>
    internal SendPendingNotifications SendPendingNotifications => new(_notifications, _users, _world.Mail, _world.Settings, UnitOfWork, _world.Clock, _currentUser);

    /// <summary>Listaa jono.</summary>
    internal ListNotifications ListNotifications => new(_notifications, _users, _currentUser);

    /// <summary>Vaihda kieli.</summary>
    internal SetLanguage SetLanguage => new(_users, _rooms, UnitOfWork, _currentUser);

    /// <summary>Tapahtumailmoitusten valinta.</summary>
    internal SetNotificationPreference SetNotificationPreference => new(_users, _rooms, UnitOfWork, _currentUser);

    /// <summary>Listaa tapahtumat.</summary>
    internal ListRoomEvents ListRoomEvents => new(_rooms, _roomEvents, _users, _world.Clock, _currentUser);

    /// <summary>Lukee yhden tapahtuman.</summary>
    internal GetRoomEvent GetRoomEvent => new(_roomEvents, _users, _world.Clock, _currentUser);

    /// <summary>
    /// Varaa pisteen lyhyesti kirjoitettuna.
    /// </summary>
    /// <param name="stationCode">Pelipiste.</param>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <param name="mode">Switch-varauksen käyttötapa.</param>
    /// <returns>Varaus tai sääntövirhe.</returns>
    internal Task<Result<BookingView>> Book(string stationCode, DateTimeOffset start, DateTimeOffset end, SwitchMode? mode = null) =>
        BookStation.Execute(new BookStationCommand(stationCode, start, end, mode), CancellationToken.None);

    /// <summary>
    /// Järjestää tapahtuman nimellä "Turnaus".
    /// </summary>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <returns>Tapahtuma ja perutut varaukset tai sääntövirhe.</returns>
    internal Task<Result<OrganizedRoomEvent>> Organize(DateTimeOffset start, DateTimeOffset end) =>
        OrganizeRoomEvent.Execute(new OrganizeRoomEventCommand("Turnaus", "Kevään turnaus", start, end), CancellationToken.None);
}
