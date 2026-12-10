using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Muistissa pidetty tila. Elää testin ajan, koska varaukset eivät saa nollautua use case -kutsujen välillä (arkkitehtuuri.md, Elinkaari).
/// Listat ovat tallennettu tila; lisäykset tulevat näkyviin vasta, kun yksikkö tallennetaan.
/// </summary>
internal sealed class InMemoryDatabase
{
    /// <summary>
    /// Luo tilan pelihuoneelle.
    /// </summary>
    /// <param name="room">Pelihuone.</param>
    internal InMemoryDatabase(GameRoom room)
    {
        Room = room;
    }

    /// <summary>Pelihuone.</summary>
    internal GameRoom Room { get; }

    /// <summary>Kirjoitusvuoro: vain yksi yksikkö kerrallaan, kuten SQLiten kirjoitustransaktio (ADR 0002).</summary>
    internal SemaphoreSlim WriteLock { get; } = new(1, 1);

    /// <summary>Pelipisteet.</summary>
    internal List<GamingStation> Stations { get; } = [];

    /// <summary>Varaukset.</summary>
    internal List<Booking> Bookings { get; } = [];

    /// <summary>Tapahtumat.</summary>
    internal List<RoomEvent> RoomEvents { get; } = [];

    /// <summary>Käyttäjät.</summary>
    internal List<User> Users { get; } = [];

    /// <summary>Estot.</summary>
    internal List<Suspension> Suspensions { get; } = [];

    /// <summary>Kirjautumiskoodit.</summary>
    internal List<LoginCode> LoginCodes { get; } = [];

    /// <summary>Laiteistunnot.</summary>
    internal List<DeviceSession> Sessions { get; } = [];

    /// <summary>Huoneen sääntöjen versiot.</summary>
    internal List<RoomGuidelines> Guidelines { get; } = [];

    /// <summary>Ilmoitusjono.</summary>
    internal List<Notification> Notifications { get; } = [];

    /// <summary>Pelit.</summary>
    internal List<Game> Games { get; } = [];

    /// <summary>Pelitoiveet.</summary>
    internal List<GameRequest> GameRequests { get; } = [];

    /// <summary>Vikailmoitukset.</summary>
    internal List<FaultReport> FaultReports { get; } = [];

    /// <summary>Tiedotteet.</summary>
    internal List<NewsPost> NewsPosts { get; } = [];

    /// <summary>Kuvien tiedot.</summary>
    internal List<RoomImage> Images { get; } = [];

    /// <summary>Kuvien tavut tunnisteittain.</summary>
    internal Dictionary<Guid, byte[]> ImageData { get; } = [];
}
