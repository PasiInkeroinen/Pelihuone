using System.Globalization;

namespace Pelihuone.Domain.Shared;

/// <summary>
/// Muotoilee sääntövirheen yksityiskohdat samalla tavalla kaikkialla (rajapinta.md, Kentät).
/// </summary>
public static class DetailFormat
{
    /// <summary>
    /// Muotoilee hetken UTC:nä ISO 8601 -muodossa, esim. <c>2027-01-11T08:00:00Z</c>.
    /// </summary>
    /// <param name="instant">Hetki.</param>
    /// <returns>Hetki merkkijonona.</returns>
    public static string Instant(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    /// <summary>
    /// Muotoilee keston minuutteina kokonaislukuna.
    /// </summary>
    /// <param name="duration">Kesto.</param>
    /// <returns>Minuutit merkkijonona.</returns>
    public static string Minutes(TimeSpan duration) =>
        ((long)duration.TotalMinutes).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Muotoilee viikonpäivän rajapinnan sanana, esim. <c>maanantai</c>.
    /// </summary>
    /// <param name="day">Viikonpäivä.</param>
    /// <returns>Viikonpäivä suomeksi pienellä alkukirjaimella.</returns>
    public static string Weekday(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "maanantai",
        DayOfWeek.Tuesday => "tiistai",
        DayOfWeek.Wednesday => "keskiviikko",
        DayOfWeek.Thursday => "torstai",
        DayOfWeek.Friday => "perjantai",
        DayOfWeek.Saturday => "lauantai",
        DayOfWeek.Sunday => "sunnuntai",
        _ => throw new ArgumentOutOfRangeException(nameof(day)),
    };
}
