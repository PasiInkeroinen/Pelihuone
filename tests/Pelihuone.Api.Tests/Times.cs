using System.Globalization;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Pelihuoneen paikalliset kellonajat hetkinä ja rajapinnan muodossa.
/// </summary>
public static class Times
{
    private static readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Helsinki");

    /// <summary>
    /// Palauttaa paikallisen kellonajan hetkenä.
    /// </summary>
    /// <param name="year">Vuosi.</param>
    /// <param name="month">Kuukausi.</param>
    /// <param name="day">Päivä.</param>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <returns>Hetki Suomen ajassa.</returns>
    public static DateTimeOffset Local(int year, int month, int day, int hour, int minute = 0)
    {
        DateTime local = new(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, _zone.GetUtcOffset(local));
    }

    /// <summary>
    /// Maanantai 11.1.2027 (spec 001:n lähtötila).
    /// </summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <returns>Hetki.</returns>
    public static DateTimeOffset Monday(int hour, int minute = 0) => Local(2027, 1, 11, hour, minute);

    /// <summary>
    /// Tiistai 12.1.2027 (spec 002:n tapahtumapäivä).
    /// </summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <returns>Hetki.</returns>
    public static DateTimeOffset Tuesday(int hour, int minute = 0) => Local(2027, 1, 12, hour, minute);

    /// <summary>
    /// Muotoilee hetken pyyntöön paikallisena aikana aikavyöhykkeen kanssa, esim. <c>2027-01-11T10:00:00+02:00</c>.
    /// </summary>
    /// <param name="instant">Hetki.</param>
    /// <returns>Teksti.</returns>
    public static string Iso(DateTimeOffset instant) => instant.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    /// <summary>
    /// Muotoilee hetken kuten vastaus: UTC:nä, esim. <c>2027-01-11T08:00:00Z</c>.
    /// </summary>
    /// <param name="instant">Hetki.</param>
    /// <returns>Teksti.</returns>
    public static string Utc(DateTimeOffset instant) => instant.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
