using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Bookings;

/// <summary>
/// Aikaväli [alku, loppu): loppuhetki ei kuulu väliin, joten 14.00–15.00 ja 15.00–16.00 eivät ole päällekkäiset.
/// Toteuttaa säännön 1. Hetket tallennetaan UTC:nä, joten kesäaika ei siirrä väliä.
/// </summary>
public sealed record TimeSlot
{
    private TimeSlot(DateTimeOffset start, DateTimeOffset end)
    {
        Start = start;
        End = end;
    }

    /// <summary>Alkuhetki UTC:nä. Kuuluu väliin.</summary>
    public DateTimeOffset Start { get; private init; }

    /// <summary>Loppuhetki UTC:nä. Ei kuulu väliin.</summary>
    public DateTimeOffset End { get; private init; }

    /// <summary>Välin kesto.</summary>
    public TimeSpan Duration => End - Start;

    /// <summary>
    /// Luo aikavälin. Toteuttaa säännön 1: alku on ennen loppua, ja kumpikin osuu aikayksikön rajalle.
    /// </summary>
    /// <param name="start">Alkuhetki missä tahansa aikavyöhykkeessä.</param>
    /// <param name="end">Loppuhetki missä tahansa aikavyöhykkeessä.</param>
    /// <param name="timeUnit">Varausasetusten aikayksikkö. Sääntö 5 takaa, että se jakaa tunnin tasan.</param>
    /// <returns>Aikaväli tai sääntövirhe <c>virheellinen-aikavali</c>.</returns>
    public static Result<TimeSlot> Create(DateTimeOffset start, DateTimeOffset end, TimeSpan timeUnit)
    {
        if (timeUnit <= TimeSpan.Zero)
        {
            return Result<TimeSlot>.Fail(new RuleViolation(RuleCodes.InvalidSettings, "Aikayksikön pitää olla pidempi kuin nolla."));
        }

        Dictionary<string, string> details = new()
        {
            ["alku"] = DetailFormat.Instant(start),
            ["loppu"] = DetailFormat.Instant(end),
        };

        if (end <= start)
        {
            return Result<TimeSlot>.Fail(new RuleViolation(RuleCodes.InvalidTimeSlot, "Lopun pitää olla alun jälkeen.", details));
        }

        // Tunnin jakava yksikkö osuu samoihin rajoihin UTC:nä ja paikallisessa ajassa,
        // koska Suomen aikavyöhykkeet poikkeavat UTC:stä tasatunneissa.
        if (start.UtcTicks % timeUnit.Ticks != 0 || end.UtcTicks % timeUnit.Ticks != 0)
        {
            details["aikayksikko"] = DetailFormat.Minutes(timeUnit);
            return Result<TimeSlot>.Fail(new RuleViolation(
                RuleCodes.InvalidTimeSlot,
                $"Alun ja lopun pitää osua {DetailFormat.Minutes(timeUnit)} minuutin rajalle.",
                details));
        }

        return Result<TimeSlot>.Ok(new TimeSlot(start.ToUniversalTime(), end.ToUniversalTime()));
    }

    /// <summary>
    /// Kertoo, onko väleillä yhteistä aikaa. Toteuttaa säännön 1 puoliavoimuuden: peräkkäiset välit eivät ole päällekkäin.
    /// </summary>
    /// <param name="other">Toinen väli.</param>
    /// <returns>Tosi, jos välit ovat päällekkäin.</returns>
    public bool Overlaps(TimeSlot other) => Start < other.End && other.Start < End;

    /// <summary>
    /// Kertoo, kuuluuko hetki väliin.
    /// </summary>
    /// <param name="instant">Hetki.</param>
    /// <returns>Tosi, jos alku ≤ hetki &lt; loppu.</returns>
    public bool Contains(DateTimeOffset instant) => Start <= instant && instant < End;

    /// <summary>
    /// Kertoo, onko väli alkanut hetkellä <paramref name="now"/>.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Tosi, jos nyt ≥ alku.</returns>
    public bool HasStartedAt(DateTimeOffset now) => now >= Start;
}
