using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Users;
using System.Globalization;
using System.Text;

namespace Pelihuone.Application.Notifications;

/// <summary>
/// Ilmoitusten tekstit suomeksi ja englanniksi (säännöt 28 ja 31). Ajat pelihuoneen paikallisena aikana.
/// Tekstissä ei ole sähköpostiosoitteita, koodeja eikä tiivisteitä (kielto 8).
/// </summary>
internal static class NotificationTexts
{
    private static readonly string[] _finnishWeekdays = ["su", "ma", "ti", "ke", "to", "pe", "la"];
    private static readonly string[] _englishWeekdays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private static readonly string[] _englishMonths = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    /// <summary>
    /// Uusi tapahtuma.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <param name="name">Tapahtuman nimi.</param>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <returns>Aihe ja teksti.</returns>
    internal static (string Subject, string Body) RoomEventOrganized(Language language, string name, DateTimeOffset start, DateTimeOffset end, GameRoom room) =>
        language == Language.English
            ? ($"Game room: new event {name}",
               $"The event {name} will be held in the game room on {Span(language, start, end, room)}. The event reserves the whole room, so stations cannot be booked during it.\n\nYou can turn off event notifications in your account.")
            : ($"Pelihuone: uusi tapahtuma {name}",
               $"Pelihuoneessa on tapahtuma {name} {Span(language, start, end, room)}. Tapahtuma varaa koko huoneen, joten pisteitä ei voi varata sen aikana.\n\nVoit kytkeä tapahtumailmoitukset pois omasta tilistäsi.");

    /// <summary>
    /// Tapahtuma peruttu.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <param name="name">Tapahtuman nimi.</param>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <returns>Aihe ja teksti.</returns>
    internal static (string Subject, string Body) RoomEventCancelled(Language language, string name, DateTimeOffset start, DateTimeOffset end, GameRoom room) =>
        language == Language.English
            ? ($"Game room: event {name} cancelled",
               $"The event {name} on {Span(language, start, end, room)} has been cancelled. Stations can be booked for that time again.")
            : ($"Pelihuone: tapahtuma {name} peruttu",
               $"Tapahtuma {name} {Span(language, start, end, room)} on peruttu. Pisteitä voi taas varata tälle ajalle.");

    /// <summary>
    /// Varaus peruttu tapahtuman vuoksi.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <param name="stationCode">Pelipiste.</param>
    /// <param name="start">Varauksen alku.</param>
    /// <param name="end">Varauksen loppu.</param>
    /// <param name="eventName">Tapahtuman nimi.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <returns>Aihe ja teksti.</returns>
    internal static (string Subject, string Body) BookingCancelledByRoomEvent(Language language, string stationCode, DateTimeOffset start, DateTimeOffset end, string eventName, GameRoom room) =>
        language == Language.English
            ? ("Game room: your booking was cancelled",
               $"Your booking {stationCode} on {Span(language, start, end, room)} was cancelled because of the event {eventName}. The time was returned to your daily quota.")
            : ("Pelihuone: varauksesi peruttiin",
               $"Varauksesi {stationCode} {Span(language, start, end, room)} peruttiin, koska huoneessa on tapahtuma {eventName}. Aika palautui päiväkiintiöösi.");

    /// <summary>
    /// Admin perui varauksen.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <param name="stationCode">Pelipiste.</param>
    /// <param name="start">Varauksen alku.</param>
    /// <param name="end">Varauksen loppu.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <returns>Aihe ja teksti.</returns>
    internal static (string Subject, string Body) BookingCancelledByAdmin(Language language, string stationCode, DateTimeOffset start, DateTimeOffset end, GameRoom room) =>
        language == Language.English
            ? ("Game room: your booking was cancelled",
               $"An admin cancelled your booking {stationCode} on {Span(language, start, end, room)}.")
            : ("Pelihuone: varauksesi peruttiin",
               $"Admin perui varauksesi {stationCode} {Span(language, start, end, room)}.");

    /// <summary>
    /// Käyttäjä estetty.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <param name="end">Eston loppu.</param>
    /// <param name="reason">Syy.</param>
    /// <param name="cancelled">Eston perumat varaukset (piste, alku, loppu).</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <returns>Aihe ja teksti.</returns>
    internal static (string Subject, string Body) Suspended(
        Language language,
        DateTimeOffset end,
        string reason,
        IReadOnlyList<(string StationCode, DateTimeOffset Start, DateTimeOffset End)> cancelled,
        GameRoom room)
    {
        bool english = language == Language.English;
        StringBuilder body = new();
        body.Append(english
            ? $"You cannot book stations until {Moment(language, end, room)}."
            : $"Varaaminen on estetty {Moment(language, end, room)} asti.");
        if (!string.IsNullOrWhiteSpace(reason))
        {
            body.Append(english ? $"\nReason: {reason}" : $"\nSyy: {reason}");
        }

        body.Append("\n\n");
        if (cancelled.Count == 0)
        {
            body.Append(english ? "No bookings were cancelled." : "Eston ajalle ei osunut varauksia.");
        }
        else
        {
            body.Append(english ? "Cancelled bookings:" : "Perutut varaukset:");
            foreach ((string stationCode, DateTimeOffset start, DateTimeOffset bookingEnd) in cancelled)
            {
                body.Append(CultureInfo.InvariantCulture, $"\n- {stationCode} {Span(language, start, bookingEnd, room)}");
            }
        }

        return (english ? "Game room: booking suspended" : "Pelihuone: varaaminen estetty", body.ToString());
    }

    /// <summary>
    /// Vikailmoitus adminille.
    /// </summary>
    /// <param name="language">Kieli.</param>
    /// <param name="stationCode">Pelipiste.</param>
    /// <param name="description">Kuvaus.</param>
    /// <param name="reporter">Ilmoittajan näyttönimi tai <c>null</c>.</param>
    /// <returns>Aihe ja teksti.</returns>
    internal static (string Subject, string Body) FaultReported(Language language, string stationCode, string description, string? reporter) =>
        language == Language.English
            ? ($"Game room: fault report {stationCode}",
               $"{reporter ?? "A user"} reported a fault in station {stationCode}:\n\n{description}")
            : ($"Pelihuone: vikailmoitus {stationCode}",
               $"{reporter ?? "Käyttäjä"} ilmoitti viasta pisteessä {stationCode}:\n\n{description}");

    // Esim. "ti 12.1.2027 klo 10.00–11.00" tai "Tue 12 Jan 2027 10:00–11:00".
    private static string Span(Language language, DateTimeOffset start, DateTimeOffset end, GameRoom room)
    {
        DateTimeOffset localStart = room.ToLocal(start);
        DateTimeOffset localEnd = room.ToLocal(end);
        return language == Language.English
            ? $"{Date(language, localStart)} {Time(language, localStart)}–{Time(language, localEnd)}"
            : $"{Date(language, localStart)} klo {Time(language, localStart)}–{Time(language, localEnd)}";
    }

    private static string Moment(Language language, DateTimeOffset instant, GameRoom room)
    {
        DateTimeOffset local = room.ToLocal(instant);
        return language == Language.English
            ? $"{Date(language, local)} {Time(language, local)}"
            : $"{Date(language, local)} klo {Time(language, local)}";
    }

    private static string Date(Language language, DateTimeOffset local) =>
        language == Language.English
            ? string.Create(CultureInfo.InvariantCulture, $"{_englishWeekdays[(int)local.DayOfWeek]} {local.Day} {_englishMonths[local.Month - 1]} {local.Year}")
            : string.Create(CultureInfo.InvariantCulture, $"{_finnishWeekdays[(int)local.DayOfWeek]} {local.Day}.{local.Month}.{local.Year}");

    private static string Time(Language language, DateTimeOffset local) =>
        local.ToString(language == Language.English ? "HH':'mm" : "HH'.'mm", CultureInfo.InvariantCulture);
}
