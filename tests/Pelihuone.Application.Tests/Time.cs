namespace Pelihuone.Application.Tests;

/// <summary>
/// Pelihuoneen paikalliset kellonajat hetkinä.
/// </summary>
internal static class Time
{
    /// <summary>Pelihuoneen aikavyöhyke.</summary>
    internal const string TimeZoneId = "Europe/Helsinki";

    /// <summary>
    /// Palauttaa paikallisen kellonajan hetkenä.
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
    /// Maanantai 11.1.2027.
    /// </summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <returns>Hetki.</returns>
    internal static DateTimeOffset Monday(int hour, int minute = 0) => Local(2027, 1, 11, hour, minute);

    /// <summary>
    /// Tiistai 12.1.2027 (spec 002:n tapahtumapäivä).
    /// </summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <returns>Hetki.</returns>
    internal static DateTimeOffset Tuesday(int hour, int minute = 0) => Local(2027, 1, 12, hour, minute);
}
