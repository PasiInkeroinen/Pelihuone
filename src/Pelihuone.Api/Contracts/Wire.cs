using Pelihuone.Application.Bookings;
using Pelihuone.Application.Events;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Rajapinnan sanat ja muodot (rajapinta.md, Kentät): tilat, alustat ja käyttötavat suomeksi, hetket ISO 8601 -muodossa UTC:nä.
/// </summary>
internal static partial class Wire
{
    /// <summary>Sivutuksen oletuskoko (rajapinta.md, Paginaatio).</summary>
    internal const int DefaultPageSize = 20;

    /// <summary>
    /// Muotoilee hetken UTC:nä, esim. <c>2027-01-11T08:00:00Z</c>.
    /// </summary>
    /// <param name="instant">Hetki.</param>
    /// <returns>Hetki tekstinä.</returns>
    internal static string Instant(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    /// <summary>
    /// Kuvan laji rajapinnan sanana.
    /// </summary>
    /// <param name="kind">Laji.</param>
    /// <returns><c>tila</c> tai <c>pohjapiirros</c>.</returns>
    internal static string ImageKind(Domain.Catalog.ImageKind kind) => kind == Domain.Catalog.ImageKind.FloorPlan ? "pohjapiirros" : "tila";

    /// <summary>
    /// Tulkitsee kuvan lajin: <c>tila</c> tai <c>pohjapiirros</c>.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="kind">Laji.</param>
    /// <returns>Tosi, jos laji tunnetaan.</returns>
    internal static bool TryParseImageKind(string? value, out Domain.Catalog.ImageKind kind)
    {
        (bool known, kind) = value switch
        {
            "tila" => (true, Domain.Catalog.ImageKind.RoomPhoto),
            "pohjapiirros" => (true, Domain.Catalog.ImageKind.FloorPlan),
            _ => (false, default(Domain.Catalog.ImageKind)),
        };
        return known;
    }

    /// <summary>
    /// Muuntaa keston kokonaisiksi minuuteiksi (rajapinta.md, Kentät: kesto minuutteina).
    /// </summary>
    /// <param name="duration">Kesto.</param>
    /// <returns>Minuutit.</returns>
    internal static int Minutes(TimeSpan duration) => (int)duration.TotalMinutes;

    /// <summary>
    /// Muotoilee päivän, esim. <c>2027-01-11</c>.
    /// </summary>
    /// <param name="day">Päivä.</param>
    /// <returns>Päivä tekstinä.</returns>
    internal static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// Tulkitsee hetken. Aikavyöhyke on pakollinen (<c>Z</c> tai <c>+02:00</c>), jotta kesäaika ei arvaa (rajapinta.md, Kentät).
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="instant">Hetki.</param>
    /// <returns>Tosi, jos teksti on hetki aikavyöhykkeen kanssa.</returns>
    internal static bool TryParseInstant(string? value, out DateTimeOffset instant)
    {
        instant = default;
        return value is not null
            && ZoneSuffix().IsMatch(value)
            && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out instant);
    }

    /// <summary>
    /// Tulkitsee päivän muodossa <c>2027-01-11</c>.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="day">Päivä.</param>
    /// <returns>Tosi, jos teksti on päivä.</returns>
    internal static bool TryParseDay(string? value, out DateOnly day) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    /// <summary>
    /// Tulkitsee Switchin käyttötavan: <c>tv</c> tai <c>kasikonsoli</c>.
    /// </summary>
    /// <param name="value">Teksti tai <c>null</c>.</param>
    /// <param name="mode">Käyttötapa tai <c>null</c>.</param>
    /// <returns>Tosi, jos teksti puuttuu tai on tunnettu käyttötapa.</returns>
    internal static bool TryParseMode(string? value, out SwitchMode? mode)
    {
        mode = value switch
        {
            null => null,
            "tv" => SwitchMode.Tv,
            "kasikonsoli" => SwitchMode.Handheld,
            _ => null,
        };
        return value is null or "tv" or "kasikonsoli";
    }

    /// <summary>
    /// Käyttötapa rajapinnan sanana.
    /// </summary>
    /// <param name="mode">Käyttötapa.</param>
    /// <returns><c>tv</c>, <c>kasikonsoli</c> tai <c>null</c>.</returns>
    internal static string? Mode(SwitchMode? mode) => mode switch
    {
        SwitchMode.Tv => "tv",
        SwitchMode.Handheld => "kasikonsoli",
        _ => null,
    };

    /// <summary>
    /// Varauksen tila rajapinnan sanana.
    /// </summary>
    /// <param name="state">Tila.</param>
    /// <returns>Esim. <c>voimassa</c>.</returns>
    internal static string State(BookingState state) => state switch
    {
        BookingState.Active => "voimassa",
        BookingState.Cancelled => "peruttu",
        BookingState.Ended => "paattynyt",
        _ => throw new ArgumentOutOfRangeException(nameof(state)),
    };

    /// <summary>
    /// Varauksen sallittu toiminto rajapinnan sanana (ADR 0010).
    /// </summary>
    /// <param name="action">Toiminto.</param>
    /// <returns><c>peru</c>, <c>siirra</c>, <c>pidenna</c> tai <c>lopeta</c>.</returns>
    internal static string Action(BookingAction action) => action switch
    {
        BookingAction.Cancel => "peru",
        BookingAction.Move => "siirra",
        BookingAction.Extend => "pidenna",
        BookingAction.EndEarly => "lopeta",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    /// <summary>
    /// Tapahtuman sallittu toiminto rajapinnan sanana (ADR 0010).
    /// </summary>
    /// <param name="action">Toiminto.</param>
    /// <returns><c>peru</c>.</returns>
    internal static string Action(RoomEventAction action) => action switch
    {
        RoomEventAction.Cancel => "peru",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    /// <summary>
    /// Perumisen syy rajapinnan sanana.
    /// </summary>
    /// <param name="reason">Syy.</param>
    /// <returns>Esim. <c>tapahtuma</c> tai <c>null</c>.</returns>
    internal static string? Reason(CancellationReason? reason) => reason switch
    {
        CancellationReason.Booker => "varaaja",
        CancellationReason.Admin => "admin",
        CancellationReason.RoomEvent => "tapahtuma",
        CancellationReason.Suspension => "esto",
        _ => null,
    };

    /// <summary>
    /// Alusta rajapinnan sanana.
    /// </summary>
    /// <param name="platform">Alusta.</param>
    /// <returns><c>pc</c>, <c>ps5</c> tai <c>switch</c>.</returns>
    internal static string Platform(Platform platform) => platform switch
    {
        Domain.Rooms.Platform.Pc => "pc",
        Domain.Rooms.Platform.PlayStation5 => "ps5",
        Domain.Rooms.Platform.NintendoSwitch => "switch",
        _ => throw new ArgumentOutOfRangeException(nameof(platform)),
    };

    /// <summary>
    /// Pelipisteen tila rajapinnan sanana.
    /// </summary>
    /// <param name="status">Tila.</param>
    /// <returns><c>kaytossa</c>, <c>huollossa</c> tai <c>poistettu</c>.</returns>
    internal static string StationStatus(StationStatus status) => status switch
    {
        Domain.Rooms.StationStatus.InUse => "kaytossa",
        Domain.Rooms.StationStatus.Maintenance => "huollossa",
        Domain.Rooms.StationStatus.Removed => "poistettu",
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };

    /// <summary>
    /// Rooli rajapinnan sanana.
    /// </summary>
    /// <param name="role">Rooli.</param>
    /// <returns><c>vierailija</c>, <c>opiskelija</c> tai <c>admin</c>.</returns>
    internal static string Role(Domain.Users.Role role) => role switch
    {
        Domain.Users.Role.Visitor => "vierailija",
        Domain.Users.Role.Student => "opiskelija",
        Domain.Users.Role.Admin => "admin",
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };

    /// <summary>
    /// Tulkitsee alustan: <c>pc</c>, <c>ps5</c> tai <c>switch</c>.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="platform">Alusta.</param>
    /// <returns>Tosi, jos alusta tunnetaan.</returns>
    internal static bool TryParsePlatform(string? value, out Platform platform)
    {
        (bool known, platform) = value switch
        {
            "pc" => (true, Domain.Rooms.Platform.Pc),
            "ps5" => (true, Domain.Rooms.Platform.PlayStation5),
            "switch" => (true, Domain.Rooms.Platform.NintendoSwitch),
            _ => (false, default(Platform)),
        };
        return known;
    }

    /// <summary>
    /// Tulkitsee asetettavan pisteen tilan: <c>kaytossa</c> tai <c>huollossa</c>.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="status">Tila.</param>
    /// <returns>Tosi, jos tila tunnetaan.</returns>
    internal static bool TryParseStationStatus(string? value, out StationStatus status)
    {
        (bool known, status) = value switch
        {
            "kaytossa" => (true, Domain.Rooms.StationStatus.InUse),
            "huollossa" => (true, Domain.Rooms.StationStatus.Maintenance),
            _ => (false, default(StationStatus)),
        };
        return known;
    }

    /// <summary>
    /// Tulkitsee roolin: <c>vierailija</c>, <c>opiskelija</c> tai <c>admin</c>.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="role">Rooli.</param>
    /// <returns>Tosi, jos rooli tunnetaan.</returns>
    internal static bool TryParseRole(string? value, out Domain.Users.Role role)
    {
        (bool known, role) = value switch
        {
            "vierailija" => (true, Domain.Users.Role.Visitor),
            "opiskelija" => (true, Domain.Users.Role.Student),
            "admin" => (true, Domain.Users.Role.Admin),
            _ => (false, default(Domain.Users.Role)),
        };
        return known;
    }

    /// <summary>
    /// Kieli rajapinnan sanana.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <returns><c>fi</c> tai <c>en</c>.</returns>
    internal static string Language(Domain.Users.Language language) => language == Domain.Users.Language.English ? "en" : "fi";

    /// <summary>
    /// Tulkitsee kielen: <c>fi</c> tai <c>en</c>.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="language">Kieli.</param>
    /// <returns>Tosi, jos kieli tunnetaan.</returns>
    internal static bool TryParseLanguage(string? value, out Domain.Users.Language language)
    {
        (bool known, language) = value switch
        {
            "fi" => (true, Domain.Users.Language.Finnish),
            "en" => (true, Domain.Users.Language.English),
            _ => (false, default(Domain.Users.Language)),
        };
        return known;
    }

    /// <summary>
    /// Ilmoituksen laji rajapinnan sanana.
    /// </summary>
    /// <param name="kind">Laji.</param>
    /// <returns>Esim. <c>tapahtuma-jarjestetty</c>.</returns>
    internal static string NotificationKind(Domain.Notifications.NotificationKind kind) => kind switch
    {
        Domain.Notifications.NotificationKind.RoomEventOrganized => "tapahtuma-jarjestetty",
        Domain.Notifications.NotificationKind.RoomEventCancelled => "tapahtuma-peruttu",
        Domain.Notifications.NotificationKind.BookingCancelledByRoomEvent => "varaus-peruttu-tapahtuma",
        Domain.Notifications.NotificationKind.BookingCancelledByAdmin => "varaus-peruttu-admin",
        Domain.Notifications.NotificationKind.Suspended => "esto",
        Domain.Notifications.NotificationKind.FaultReported => "vikailmoitus",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>
    /// Ilmoituksen tila rajapinnan sanana.
    /// </summary>
    /// <param name="status">Tila.</param>
    /// <returns><c>odottaa</c>, <c>lahetetty</c> tai <c>epaonnistunut</c>.</returns>
    internal static string NotificationStatus(Domain.Notifications.NotificationStatus status) => status switch
    {
        Domain.Notifications.NotificationStatus.Pending => "odottaa",
        Domain.Notifications.NotificationStatus.Sent => "lahetetty",
        Domain.Notifications.NotificationStatus.Failed => "epaonnistunut",
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };

    /// <summary>
    /// Tulkitsee ilmoituksen tilan.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="status">Tila.</param>
    /// <returns>Tosi, jos tila tunnetaan.</returns>
    internal static bool TryParseNotificationStatus(string? value, out Domain.Notifications.NotificationStatus status)
    {
        (bool known, status) = value switch
        {
            "odottaa" => (true, Domain.Notifications.NotificationStatus.Pending),
            "lahetetty" => (true, Domain.Notifications.NotificationStatus.Sent),
            "epaonnistunut" => (true, Domain.Notifications.NotificationStatus.Failed),
            _ => (false, default(Domain.Notifications.NotificationStatus)),
        };
        return known;
    }

    /// <summary>Viikonpäivät rajapinnan sanoina (<see cref="DetailFormat.Weekday"/>).</summary>
    internal static readonly IReadOnlyDictionary<string, DayOfWeek> Weekdays =
        Enum.GetValues<DayOfWeek>().ToDictionary(DetailFormat.Weekday);

    /// <summary>
    /// Viikonpäivä rajapinnan sanana.
    /// </summary>
    /// <param name="day">Viikonpäivä.</param>
    /// <returns>Esim. <c>maanantai</c>.</returns>
    internal static string Weekday(DayOfWeek day) => DetailFormat.Weekday(day);

    /// <summary>
    /// Muotoilee kellonajan muodossa <c>07:00</c>.
    /// </summary>
    /// <param name="time">Kellonaika.</param>
    /// <returns>Teksti.</returns>
    internal static string Time(TimeOnly time) => time.ToString("HH':'mm", CultureInfo.InvariantCulture);

    /// <summary>
    /// Tulkitsee kellonajan muodossa <c>07:00</c>.
    /// </summary>
    /// <param name="value">Teksti.</param>
    /// <param name="time">Kellonaika.</param>
    /// <returns>Tosi, jos muoto on oikea.</returns>
    internal static bool TryParseTime(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, "HH':'mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$", RegexOptions.IgnoreCase)]
    private static partial Regex ZoneSuffix();
}
