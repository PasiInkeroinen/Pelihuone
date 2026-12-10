using Pelihuone.Application.Tests.Fakes;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Spec 001:n lähtötila: kello ma 11.1.2027 klo 8.00, pisteet PC-1…PC-6, PS5 ja SWITCH, käyttäjät 123, 456 ja 900,
/// huoneen säännöt versio 1. Varausasetusten oletusarvot ovat vain täällä ja <c>appsettings.json</c>:ssa (kielto 9).
/// </summary>
internal sealed class TestWorld
{
    /// <summary>
    /// Luo lähtötilan.
    /// </summary>
    internal TestWorld()
    {
        Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> weekdays = new();
        foreach (DayOfWeek day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            weekdays[day] = (new TimeOnly(7, 0), new TimeOnly(16, 0));
        }

        GameRoom room = GameRoom.Create("Pelihuone", Time.TimeZoneId, OpeningHours.Create(weekdays).Value, Policy()).Value;
        room.SetOpeningException(OpeningException.Create(new DateOnly(2027, 1, 15), null, null).Value);

        Database = new InMemoryDatabase(room);
        Clock = new FixedClock(Time.Monday(8));

        foreach (string code in new[] { "PC-1", "PC-2", "PC-3", "PC-4", "PC-5", "PC-6" })
        {
            Database.Stations.Add(GamingStation.Create(code, Platform.Pc, null).Value);
        }

        Database.Stations.Add(GamingStation.Create("PS5", Platform.PlayStation5, null).Value);
        Database.Stations.Add(GamingStation.Create("SWITCH", Platform.NintendoSwitch, null).Value);
        Database.Guidelines.Add(RoomGuidelines.Create("Siivoa jälkesi.", "Kampus, huone A123", null, Time.Monday(0)).Value);

        User123 = AddUser("opiskelija123@example.test", Role.Student, "Pelaaja 123", acceptGuidelines: true);
        User456 = AddUser("opiskelija456@example.test", Role.Student, "Pelaaja 456", acceptGuidelines: true);
        Admin900 = AddUser("admin900@example.test", Role.Admin, "Admin 900", acceptGuidelines: true);
    }

    /// <summary>Tila.</summary>
    internal InMemoryDatabase Database { get; }

    /// <summary>Kello, jota testi siirtää.</summary>
    internal FixedClock Clock { get; }

    /// <summary>Ennustettava tiivistäjä.</summary>
    internal FakeCodeHasher Hasher { get; } = new();

    /// <summary>Spec 005:n asetukset.</summary>
    internal FakeSystemSettings Settings { get; } = new();

    /// <summary>Lähetetyt kirjautumiskoodit.</summary>
    internal RecordingEmailSender Mail { get; } = new();

    /// <summary>Opiskelija 123.</summary>
    internal Guid User123 { get; }

    /// <summary>Opiskelija 456.</summary>
    internal Guid User456 { get; }

    /// <summary>Admin 900.</summary>
    internal Guid Admin900 { get; }

    /// <summary>Vierailijan pyynnöt.</summary>
    internal TestScope Visitor => new(this, new FakeCurrentUser(null, Role.Visitor));

    /// <summary>
    /// Luo lähtötilan varausasetukset; yksittäisen arvon voi vaihtaa.
    /// </summary>
    /// <param name="maximumHours">Enimmäiskesto tunteina.</param>
    /// <param name="timeUnitMinutes">Aikayksikkö minuutteina.</param>
    /// <returns>Varausasetukset.</returns>
    internal static BookingPolicy Policy(int maximumHours = 4, int timeUnitMinutes = 15) =>
        BookingPolicy.Create(
            TimeSpan.FromMinutes(timeUnitMinutes),
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(maximumHours),
            TimeSpan.FromHours(4),
            TimeSpan.FromDays(60)).Value;

    /// <summary>
    /// Palauttaa käyttäjän pyynnöt omalla yksiköllä, kuten yksi HTTP-pyyntö.
    /// </summary>
    /// <param name="userId">Käyttäjä.</param>
    /// <returns>Pyynnön use caset.</returns>
    internal TestScope As(Guid userId)
    {
        User user = Database.Users.Single(u => u.Id == userId);
        return new TestScope(this, new FakeCurrentUser(user.Id, user.Role));
    }

    /// <summary>
    /// Lisää käyttäjän suoraan tilaan.
    /// </summary>
    /// <param name="email">Sähköpostiosoite.</param>
    /// <param name="role">Rooli.</param>
    /// <param name="displayName">Näyttönimi tai <c>null</c>.</param>
    /// <param name="acceptGuidelines">Hyväksyykö käyttäjä säännöt versio 1.</param>
    /// <returns>Käyttäjän tunniste.</returns>
    internal Guid AddUser(string email, Role role, string? displayName, bool acceptGuidelines)
    {
        User user = User.Create(Email.Create(email).Value, role, Time.Monday(0)).Value;
        if (displayName is not null)
        {
            user.SetDisplayName(displayName);
        }

        if (acceptGuidelines)
        {
            user.AcceptGuidelines(1);
        }

        Database.Users.Add(user);
        return user.Id;
    }
}
