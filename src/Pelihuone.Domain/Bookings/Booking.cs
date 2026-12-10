using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Bookings;

/// <summary>
/// Varaus: yhden käyttäjän oikeus yhteen pelipisteeseen yhden aikavälin ajan.
/// Tallennettu tila on <see cref="BookingStatus"/>; päättynyt lasketaan (<see cref="StatusAt(DateTimeOffset)"/>).
/// </summary>
public sealed class Booking
{
    private Booking(Guid id, Guid userId, string stationCode, TimeSlot slot, SwitchMode? mode, bool usesSharedTv, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        StationCode = stationCode;
        Slot = slot;
        Mode = mode;
        UsesSharedTv = usesSharedTv;
        CreatedAt = createdAt;
        Status = BookingStatus.Active;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta (arkkitehtuuri.md, Konventiot).
    private Booking()
    {
        StationCode = null!;
        Slot = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Varaajan tunniste.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Pelipisteen tunnus, esim. <c>PC-4</c>.</summary>
    public string StationCode { get; private set; }

    /// <summary>Aikaväli.</summary>
    public TimeSlot Slot { get; private set; }

    /// <summary>Switch-varauksen käyttötapa; muilla <c>null</c>.</summary>
    public SwitchMode? Mode { get; private set; }

    /// <summary>Varaako varaus yhteisen TV:n (sääntö 17). Kiinnitetään, kun piste ja käyttötapa valitaan.</summary>
    public bool UsesSharedTv { get; private set; }

    /// <summary>Tallennettu tila.</summary>
    public BookingStatus Status { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Perumishetki tai <c>null</c>.</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Perujan tunniste tai <c>null</c>.</summary>
    public Guid? CancelledBy { get; private set; }

    /// <summary>Perumisen syy tai <c>null</c>.</summary>
    public CancellationReason? CancellationReason { get; private set; }

    /// <summary>Etuajassa lopettamisen hetki tai <c>null</c> (sääntö 11).</summary>
    public DateTimeOffset? EndedEarlyAt { get; private set; }

    /// <summary>Etuajassa lopettajan tunniste tai <c>null</c>.</summary>
    public Guid? EndedEarlyBy { get; private set; }

    /// <summary>
    /// Luo varauksen. Toteuttaa säännöt 2 (aukioloaika), 3 (kesto), 4 (ei menneisyyteen, horisontti), 6 (piste käytössä)
    /// ja 7 (käyttötapa) tässä järjestyksessä. Sääntö 1 on tarkistettu jo aikavälin luonnissa.
    /// </summary>
    /// <param name="userId">Varaaja.</param>
    /// <param name="station">Pelipiste.</param>
    /// <param name="slot">Aikaväli.</param>
    /// <param name="mode">Switch-varauksen käyttötapa tai <c>null</c>.</param>
    /// <param name="room">Pelihuone, jonka aukioloajat ja varausasetukset pätevät.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Varaus tai ensimmäisen hylkäävän säännön virhe.</returns>
    public static Result<Booking> Create(Guid userId, GamingStation station, TimeSlot slot, SwitchMode? mode, GameRoom room, DateTimeOffset now)
    {
        Result check = CheckSlot(station, slot, mode, room, now);
        if (check.IsFailure)
        {
            return Result<Booking>.Fail(check.Violation);
        }

        return Result<Booking>.Ok(new Booking(Guid.NewGuid(), userId, station.Code, slot, mode, station.UsesSharedTv(mode), now));
    }

    /// <summary>
    /// Kertoo, varaako varaus pisteen ja kuluttaako se päiväkiintiötä. Toteuttaa säännön 8: peruttu varaus ei ole voimassa.
    /// </summary>
    /// <param name="now">Nyt-hetki. Ei vaikuta, koska raukeamista ei ole (sääntö 10 poistettu, C4); kutsut pysyvät samanlaisina kuin <see cref="StatusAt(DateTimeOffset)"/>.</param>
    /// <returns>Tosi, jos varaus on voimassa.</returns>
    public bool IsActive(DateTimeOffset now)
    {
        _ = now;
        return Status != BookingStatus.Cancelled;
    }

    /// <summary>
    /// Laskee varauksen tilan hetkellä nyt. Päättynyttä ei tallenneta (kielto 6).
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Laskettu tila.</returns>
    public BookingState StatusAt(DateTimeOffset now)
    {
        if (Status == BookingStatus.Cancelled)
        {
            return BookingState.Cancelled;
        }

        if (now >= Slot.End)
        {
            return BookingState.Ended;
        }

        return BookingState.Active;
    }

    /// <summary>
    /// Lopettaa käynnissä olevan varauksen etuajassa. Toteuttaa säännön 11: loppu siirtyy lopetushetkestä aikayksikön rajalle
    /// ylöspäin, jolloin piste vapautuu ja lopetuksen jälkeinen aika ei kuluta päiväkiintiötä (sääntö 16).
    /// </summary>
    /// <param name="by">Lopettajan tunniste.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="policy">Varausasetukset (aikayksikkö).</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>jo-peruttu</c>, <c>jo-lopetettu</c> tai <c>ei-kaynnissa</c>.</returns>
    public Result EndEarly(Guid by, DateTimeOffset now, BookingPolicy policy)
    {
        Result inProgress = CanEndEarly(now);
        if (inProgress.IsFailure)
        {
            return inProgress;
        }

        // Pyöristys ylös samalla tavalla kuin TimeSlot tarkistaa rajan (UTC-tikit). Alkuhetkellä lopetettu varaa yhden yksikön,
        // jotta väli ei ole tyhjä; alkanutta varausta ei voi muuttaa perutuksi (sääntö 9).
        long remainder = now.UtcTicks % policy.TimeUnit.Ticks;
        DateTimeOffset end = remainder == 0 ? now : now.AddTicks(policy.TimeUnit.Ticks - remainder);
        if (end <= Slot.Start)
        {
            end = Slot.Start + policy.TimeUnit;
        }

        if (end < Slot.End)
        {
            Slot = TimeSlot.Create(Slot.Start, end, policy.TimeUnit).Value;
        }

        EndedEarlyAt = now;
        EndedEarlyBy = by;
        return Result.Ok();
    }

    /// <summary>
    /// Peruu varauksen. Toteuttaa säännön 9: peru vain ennen alkua, perui sen kuka tahansa.
    /// </summary>
    /// <param name="by">Perujan tunniste.</param>
    /// <param name="reason">Perumisen syy.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>jo-peruttu</c> tai <c>jo-alkanut</c>.</returns>
    public Result Cancel(Guid by, CancellationReason reason, DateTimeOffset now)
    {
        Result notStarted = EnsureNotStarted(now, "perua");
        if (notStarted.IsFailure)
        {
            return notStarted;
        }

        Status = BookingStatus.Cancelled;
        CancelledAt = now;
        CancelledBy = by;
        CancellationReason = reason;
        return Result.Ok();
    }

    /// <summary>
    /// Siirtää varauksen toiseen aikaväliin tai pisteeseen. Toteuttaa säännön 12: vain ennen alkua,
    /// ja uusi väli tarkistetaan säännöillä 2–7 kuin uusi varaus.
    /// </summary>
    /// <param name="station">Uusi tai sama pelipiste.</param>
    /// <param name="slot">Uusi aikaväli.</param>
    /// <param name="mode">Switch-varauksen käyttötapa tai <c>null</c>.</param>
    /// <param name="room">Pelihuone.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai ensimmäisen hylkäävän säännön virhe.</returns>
    public Result Move(GamingStation station, TimeSlot slot, SwitchMode? mode, GameRoom room, DateTimeOffset now)
    {
        Result notStarted = EnsureNotStarted(now, "siirtää");
        if (notStarted.IsFailure)
        {
            return notStarted;
        }

        Result check = CheckSlot(station, slot, mode, room, now);
        if (check.IsFailure)
        {
            return check;
        }

        StationCode = station.Code;
        Slot = slot;
        Mode = mode;
        UsesSharedTv = station.UsesSharedTv(mode);
        return Result.Ok();
    }

    /// <summary>
    /// Pidentää varausta siirtämällä loppua myöhemmäksi. Toteuttaa säännön 12: alkanutta varausta ei pidennetä.
    /// </summary>
    /// <param name="station">Varauksen pelipiste.</param>
    /// <param name="newEnd">Uusi loppuhetki, myöhemmin kuin nykyinen.</param>
    /// <param name="room">Pelihuone.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai ensimmäisen hylkäävän säännön virhe.</returns>
    public Result Extend(GamingStation station, DateTimeOffset newEnd, GameRoom room, DateTimeOffset now)
    {
        Result<TimeSlot> slot = ExtendedSlot(newEnd, room.Policy.TimeUnit, now);
        if (slot.IsFailure)
        {
            return Result.Fail(slot.Violation);
        }

        return Move(station, slot.Value, Mode, room, now);
    }

    /// <summary>
    /// Kertoo muuttamatta mitään, voiko varausta vielä siirtää, pidentää tai perua (säännöt 9 ja 12). Use case tarkistaa tämän ennen
    /// sääntöjä 14–19, jotta hylätty muutos ei jätä varausta puoliksi muutetuksi. Sallitut toiminnot (ADR 0010) lasketaan tästä.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>jo-peruttu</c> tai <c>jo-alkanut</c>.</returns>
    public Result CanChange(DateTimeOffset now) => EnsureNotStarted(now, "muuttaa");

    /// <summary>
    /// Kertoo muuttamatta mitään, voiko varauksen lopettaa etuajassa (sääntö 11): varaus on voimassa, sitä ei ole jo lopetettu,
    /// ja se on käynnissä hetkellä nyt. Lopetettu varaus on käynnissä vielä uuteen loppuunsa asti, mutta sitä ei lopeteta toista kertaa.
    /// <see cref="EndEarly(Guid, DateTimeOffset, BookingPolicy)"/> käyttää samaa tarkistusta, joten sallitut toiminnot (ADR 0010) eivät eroa siitä.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>jo-peruttu</c>, <c>jo-lopetettu</c> tai <c>ei-kaynnissa</c>.</returns>
    public Result CanEndEarly(DateTimeOffset now)
    {
        if (Status == BookingStatus.Cancelled)
        {
            return Result.Fail(new RuleViolation(RuleCodes.AlreadyCancelled, "Varaus on jo peruttu."));
        }

        if (EndedEarlyAt is not null)
        {
            return Result.Fail(new RuleViolation(RuleCodes.AlreadyEnded, "Varaus on jo lopetettu."));
        }

        if (!Slot.Contains(now))
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.NotInProgress,
                "Vain käynnissä olevan varauksen voi lopettaa.",
                new Dictionary<string, string> { ["alku"] = DetailFormat.Instant(Slot.Start), ["loppu"] = DetailFormat.Instant(Slot.End) }));
        }

        return Result.Ok();
    }

    /// <summary>
    /// Laskee pidennetyn aikavälin muuttamatta varausta. Toteuttaa säännön 12: vain ennen alkua ja vain myöhemmäksi.
    /// </summary>
    /// <param name="newEnd">Uusi loppuhetki.</param>
    /// <param name="timeUnit">Aikayksikkö (sääntö 1).</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Uusi aikaväli tai sääntövirhe.</returns>
    public Result<TimeSlot> ExtendedSlot(DateTimeOffset newEnd, TimeSpan timeUnit, DateTimeOffset now)
    {
        Result notStarted = EnsureNotStarted(now, "pidentää");
        if (notStarted.IsFailure)
        {
            return Result<TimeSlot>.Fail(notStarted.Violation);
        }

        if (newEnd <= Slot.End)
        {
            return Result<TimeSlot>.Fail(new RuleViolation(RuleCodes.InvalidTimeSlot, "Pidennetyn lopun pitää olla nykyisen lopun jälkeen."));
        }

        return TimeSlot.Create(Slot.Start, newEnd, timeUnit);
    }

    private static Result CheckSlot(GamingStation station, TimeSlot slot, SwitchMode? mode, GameRoom room, DateTimeOffset now)
    {
        Result[] checks =
        [
            room.IsOpen(slot),
            room.Policy.CheckDuration(slot),
            room.Policy.CheckWindow(slot, now),
            station.CanBook(mode),
        ];

        // Ensimmäinen hylkäävä sääntö numerojärjestyksessä ratkaisee (rajapinta.md, Statuskoodit).
        foreach (Result check in checks)
        {
            if (check.IsFailure)
            {
                return check;
            }
        }

        return Result.Ok();
    }

    private Result EnsureNotStarted(DateTimeOffset now, string action)
    {
        if (Status == BookingStatus.Cancelled)
        {
            return Result.Fail(new RuleViolation(RuleCodes.AlreadyCancelled, "Varaus on jo peruttu."));
        }

        if (Slot.HasStartedAt(now))
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.AlreadyStarted,
                $"Alkanutta varausta ei voi {action}.",
                new Dictionary<string, string> { ["alku"] = DetailFormat.Instant(Slot.Start) }));
        }

        return Result.Ok();
    }
}
