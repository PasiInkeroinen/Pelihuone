using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Spec 001:n lähtötila kiinteistönä. Varausasetusten oletusarvot ovat vain täällä ja <c>appsettings.json</c>:ssa (kielto 9).
/// </summary>
internal static class Fixture
{
    /// <summary>Pelihuoneen aikavyöhyke.</summary>
    internal const string TimeZoneId = "Europe/Helsinki";

    /// <summary>Opiskelija 123.</summary>
    internal static readonly Guid User123 = Guid.Parse("00000000-0000-0000-0000-000000000123");

    /// <summary>Opiskelija 456.</summary>
    internal static readonly Guid User456 = Guid.Parse("00000000-0000-0000-0000-000000000456");

    /// <summary>Admin 900.</summary>
    internal static readonly Guid Admin900 = Guid.Parse("00000000-0000-0000-0000-000000000900");

    /// <summary>Lähtötilan kello: maanantai 11.1.2027 klo 8.00.</summary>
    internal static DateTimeOffset Now => Local(2027, 1, 11, 8);

    /// <summary>
    /// Palauttaa pelihuoneen paikallisen kellonajan hetkenä.
    /// </summary>
    /// <param name="year">Vuosi.</param>
    /// <param name="month">Kuukausi.</param>
    /// <param name="day">Päivä.</param>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <returns>Hetki Suomen ajassa.</returns>
    internal static DateTimeOffset Local(int year, int month, int day, int hour, int minute = 0)
    {
        TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        DateTime local = new(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    /// <summary>
    /// Palauttaa maanantain 11.1.2027 kellonajan hetkenä.
    /// </summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <returns>Hetki.</returns>
    internal static DateTimeOffset Monday(int hour, int minute = 0) => Local(2027, 1, 11, hour, minute);

    /// <summary>
    /// Luo lähtötilan varausasetukset; yksittäisen arvon voi vaihtaa.
    /// </summary>
    /// <param name="timeUnitMinutes">Aikayksikkö.</param>
    /// <param name="minimumMinutes">Vähimmäiskesto.</param>
    /// <param name="maximumHours">Enimmäiskesto.</param>
    /// <param name="dailyQuotaHours">Päiväkiintiö.</param>
    /// <param name="horizonDays">Varaushorisontti.</param>
    /// <returns>Varausasetukset.</returns>
    internal static BookingPolicy Policy(int timeUnitMinutes = 15, int minimumMinutes = 30, int maximumHours = 4, int dailyQuotaHours = 4, int horizonDays = 60) =>
        BookingPolicy.Create(
            TimeSpan.FromMinutes(timeUnitMinutes),
            TimeSpan.FromMinutes(minimumMinutes),
            TimeSpan.FromHours(maximumHours),
            TimeSpan.FromHours(dailyQuotaHours),
            TimeSpan.FromDays(horizonDays)).Value;

    /// <summary>
    /// Luo lähtötilan pelihuoneen: ma–pe 7–16, poikkeuspäivä 15.1.2027 suljettu.
    /// </summary>
    /// <param name="policy">Varausasetukset tai lähtötilan asetukset.</param>
    /// <returns>Pelihuone.</returns>
    internal static GameRoom Room(BookingPolicy? policy = null)
    {
        Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> weekdays = new();
        foreach (DayOfWeek day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            weekdays[day] = (new TimeOnly(7, 0), new TimeOnly(16, 0));
        }

        GameRoom room = GameRoom.Create("Pelihuone", TimeZoneId, OpeningHours.Create(weekdays).Value, policy ?? Policy()).Value;
        room.SetOpeningException(OpeningException.Create(new DateOnly(2027, 1, 15), null, null).Value);
        return room;
    }

    /// <summary>
    /// Luo käytössä olevan pelipisteen.
    /// </summary>
    /// <param name="code">Tunnus.</param>
    /// <param name="platform">Alusta.</param>
    /// <returns>Pelipiste.</returns>
    internal static GamingStation Station(string code = "PC-4", Platform platform = Platform.Pc) =>
        GamingStation.Create(code, platform, null).Value;

    /// <summary>
    /// Luo aikavälin lähtötilan aikayksiköllä.
    /// </summary>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <returns>Aikaväli tai sääntövirhe.</returns>
    internal static Result<TimeSlot> Slot(DateTimeOffset start, DateTimeOffset end) =>
        TimeSlot.Create(start, end, TimeSpan.FromMinutes(15));

    /// <summary>
    /// Luo voimassa olevan varauksen käyttäjälle 123 pisteelle PC-4 hetkellä <see cref="Now"/>.
    /// </summary>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <returns>Varaus.</returns>
    internal static Booking Booking(DateTimeOffset start, DateTimeOffset end) =>
        Domain.Bookings.Booking.Create(User123, Station(), Slot(start, end).Value, null, Room(), Now).Value;
}
