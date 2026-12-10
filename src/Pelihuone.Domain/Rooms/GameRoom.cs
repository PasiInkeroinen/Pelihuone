using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Pelihuone: omistaa aukioloajat, poikkeuspäivät ja varausasetukset. Jokainen sääntö kulkee pelihuoneen kautta,
/// vaikka niitä on tässä versiossa yksi (arkkitehtuuri.md, Ei-tavoitteet).
/// </summary>
public sealed class GameRoom
{
    private readonly List<OpeningException> _openingExceptions = [];

    private GameRoom(Guid id, string name, string timeZoneId, OpeningHours openingHours, BookingPolicy policy)
    {
        Id = id;
        Name = name;
        TimeZoneId = timeZoneId;
        OpeningHours = openingHours;
        Policy = policy;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private GameRoom()
    {
        Name = null!;
        TimeZoneId = null!;
        OpeningHours = null!;
        Policy = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Nimi asiakkaan sanoin, esim. "Pelihuone".</summary>
    public string Name { get; private set; }

    /// <summary>IANA-aikavyöhyke, jossa aukioloajat ja päivät ovat, esim. <c>Europe/Helsinki</c>.</summary>
    public string TimeZoneId { get; private set; }

    /// <summary>Viikonpäivien aukioloajat.</summary>
    public OpeningHours OpeningHours { get; private set; }

    /// <summary>Varausasetukset.</summary>
    public BookingPolicy Policy { get; private set; }

    /// <summary>Poikkeuspäivät päivämäärän mukaan järjestettynä.</summary>
    public IReadOnlyList<OpeningException> OpeningExceptions => _openingExceptions;

    /// <summary>
    /// Luo pelihuoneen.
    /// </summary>
    /// <param name="name">Nimi, ei tyhjä.</param>
    /// <param name="timeZoneId">IANA-aikavyöhyke.</param>
    /// <param name="openingHours">Aukioloajat.</param>
    /// <param name="policy">Varausasetukset.</param>
    /// <returns>Pelihuone tai sääntövirhe <c>virheellinen-arvo</c> tai <c>virheelliset-asetukset</c>.</returns>
    public static Result<GameRoom> Create(string name, string timeZoneId, OpeningHours openingHours, BookingPolicy policy)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<GameRoom>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Pelihuoneella pitää olla nimi."));
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out TimeZoneInfo? _))
        {
            return Result<GameRoom>.Fail(new RuleViolation(
                RuleCodes.InvalidSettings,
                "Aikavyöhykettä ei tunneta.",
                new Dictionary<string, string> { ["aikavyohyke"] = timeZoneId }));
        }

        return Result<GameRoom>.Ok(new GameRoom(Guid.NewGuid(), name.Trim(), timeZoneId, openingHours, policy));
    }

    /// <summary>
    /// Kertoo, onko tila auki koko aikavälin ajan. Toteuttaa säännön 2: koko väli on saman päivän aukioloajan sisällä,
    /// eikä viikonloppuna tai suljettuna poikkeuspäivänä voi varata.
    /// </summary>
    /// <param name="slot">Aikaväli.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>suljettu</c>.</returns>
    public Result IsOpen(TimeSlot slot)
    {
        TimeZoneInfo zone = Zone();
        DateTime localStart = TimeZoneInfo.ConvertTime(slot.Start, zone).DateTime;
        DateTime localEnd = TimeZoneInfo.ConvertTime(slot.End, zone).DateTime;
        DateOnly day = DateOnly.FromDateTime(localStart);

        // Sulkemisaika on aina ennen keskiyötä, joten seuraavaan päivään ulottuva väli ei ole koskaan auki.
        bool sameDay = DateOnly.FromDateTime(localEnd) == day;
        if (sameDay && TryGetOpeningHours(day, out TimeOnly opens, out TimeOnly closes)
            && TimeOnly.FromDateTime(localStart) >= opens
            && TimeOnly.FromDateTime(localEnd) <= closes)
        {
            return Result.Ok();
        }

        return Result.Fail(new RuleViolation(
            RuleCodes.Closed,
            "Tila on suljettu osan ajasta. Varauksen pitää olla kokonaan aukioloajan sisällä.",
            new Dictionary<string, string>
            {
                ["paiva"] = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                ["alku"] = DetailFormat.Instant(slot.Start),
                ["loppu"] = DetailFormat.Instant(slot.End),
            }));
    }

    /// <summary>
    /// Hakee päivän aukioloajan. Poikkeuspäivä ohittaa viikonpäivän ajan.
    /// </summary>
    /// <param name="day">Pelihuoneen paikallinen päivä.</param>
    /// <param name="opens">Avausaika, jos tila on auki.</param>
    /// <param name="closes">Sulkemisaika, jos tila on auki.</param>
    /// <returns>Tosi, jos tila on auki sinä päivänä.</returns>
    public bool TryGetOpeningHours(DateOnly day, out TimeOnly opens, out TimeOnly closes)
    {
        OpeningException? exception = _openingExceptions.Find(e => e.Day == day);
        if (exception is not null)
        {
            opens = exception.Opens ?? default;
            closes = exception.Closes ?? default;
            return !exception.IsClosed;
        }

        return OpeningHours.TryGetHours(day.DayOfWeek, out opens, out closes);
    }

    /// <summary>
    /// Palauttaa päivän aukioloajan UTC-hetkinä saatavuusnäkymää varten.
    /// </summary>
    /// <param name="day">Pelihuoneen paikallinen päivä.</param>
    /// <returns>Avaus- ja sulkemishetki tai <c>null</c>, jos tila on suljettu.</returns>
    public (DateTimeOffset Opens, DateTimeOffset Closes)? OpenPeriod(DateOnly day)
    {
        if (!TryGetOpeningHours(day, out TimeOnly opens, out TimeOnly closes))
        {
            return null;
        }

        TimeZoneInfo zone = Zone();
        DateTime localOpens = day.ToDateTime(opens);
        DateTime localCloses = day.ToDateTime(closes);
        return (
            new DateTimeOffset(localOpens, zone.GetUtcOffset(localOpens)).ToUniversalTime(),
            new DateTimeOffset(localCloses, zone.GetUtcOffset(localCloses)).ToUniversalTime());
    }

    /// <summary>
    /// Palauttaa hetken paikallisen päivän. Päiväkiintiö ja poikkeuspäivät lasketaan tällä päivällä (sääntö 16).
    /// </summary>
    /// <param name="instant">Hetki.</param>
    /// <returns>Pelihuoneen paikallinen päivä.</returns>
    public DateOnly LocalDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone()).DateTime);

    /// <summary>
    /// Palauttaa hetken pelihuoneen paikallisena aikana, esim. ilmoituksen tekstiä varten (sääntö 28).
    /// </summary>
    /// <param name="instant">Hetki.</param>
    /// <returns>Sama hetki pelihuoneen aikavyöhykkeessä.</returns>
    public DateTimeOffset ToLocal(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Zone());

    /// <summary>
    /// Palauttaa paikallisen päivän alun ja seuraavan päivän alun UTC-hetkinä.
    /// </summary>
    /// <param name="day">Pelihuoneen paikallinen päivä.</param>
    /// <returns>Päivän alku ja loppu (loppu ei kuulu päivään).</returns>
    public (DateTimeOffset Start, DateTimeOffset End) DayBounds(DateOnly day)
    {
        TimeZoneInfo zone = Zone();
        DateTime localStart = day.ToDateTime(TimeOnly.MinValue);
        DateTime localEnd = day.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return (
            new DateTimeOffset(localStart, zone.GetUtcOffset(localStart)).ToUniversalTime(),
            new DateTimeOffset(localEnd, zone.GetUtcOffset(localEnd)).ToUniversalTime());
    }

    /// <summary>
    /// Vaihtaa aukioloajat. Vanhat varaukset eivät muutu; uudet tarkistetaan uusilla ajoilla.
    /// </summary>
    /// <param name="openingHours">Uudet aukioloajat.</param>
    /// <returns>Onnistuminen.</returns>
    public Result ChangeOpeningHours(OpeningHours openingHours)
    {
        OpeningHours = openingHours;
        return Result.Ok();
    }

    /// <summary>
    /// Vaihtaa varausasetukset. Vanhat varaukset eivät muutu; uudet tarkistetaan uusilla arvoilla (arkkitehtuuri.md, Valmis).
    /// </summary>
    /// <param name="policy">Uudet varausasetukset; sääntö 5 on tarkistettu niitä luotaessa.</param>
    /// <returns>Onnistuminen.</returns>
    public Result ChangePolicy(BookingPolicy policy)
    {
        Policy = policy;
        return Result.Ok();
    }

    /// <summary>
    /// Asettaa poikkeuspäivän. Saman päivän aiempi poikkeus korvautuu.
    /// </summary>
    /// <param name="exception">Poikkeuspäivä.</param>
    /// <returns>Onnistuminen.</returns>
    public Result SetOpeningException(OpeningException exception)
    {
        _openingExceptions.RemoveAll(e => e.Day == exception.Day);
        _openingExceptions.Add(exception);
        _openingExceptions.Sort((a, b) => a.Day.CompareTo(b.Day));
        return Result.Ok();
    }

    /// <summary>
    /// Poistaa poikkeuspäivän, jolloin päivä noudattaa taas viikonpäivän aikaa.
    /// </summary>
    /// <param name="day">Päivä.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>, jos poikkeusta ei ole.</returns>
    public Result RemoveOpeningException(DateOnly day)
    {
        if (_openingExceptions.RemoveAll(e => e.Day == day) == 0)
        {
            return Result.Fail(new RuleViolation(RuleCodes.InvalidValue, "Päivälle ei ole poikkeusta."));
        }

        return Result.Ok();
    }

    private TimeZoneInfo Zone() => TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
}
