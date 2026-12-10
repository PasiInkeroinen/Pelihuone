using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Varausasetukset: raja-arvot, joilla säännöt tarkistetaan. Luetaan pelihuoneesta eikä kirjoiteta koodiin (kielto 9).
/// </summary>
public sealed record BookingPolicy
{
    private BookingPolicy(TimeSpan timeUnit, TimeSpan minimumDuration, TimeSpan maximumDuration, TimeSpan dailyQuota, TimeSpan bookingHorizon)
    {
        TimeUnit = timeUnit;
        MinimumDuration = minimumDuration;
        MaximumDuration = maximumDuration;
        DailyQuota = dailyQuota;
        BookingHorizon = bookingHorizon;
    }

    /// <summary>Askel, jonka rajoille alku ja loppu osuvat (sääntö 1).</summary>
    public TimeSpan TimeUnit { get; private init; }

    /// <summary>Varauksen vähimmäiskesto (sääntö 3).</summary>
    public TimeSpan MinimumDuration { get; private init; }

    /// <summary>Varauksen enimmäiskesto (sääntö 3). Ei koske tapahtumaa (sääntö 13).</summary>
    public TimeSpan MaximumDuration { get; private init; }

    /// <summary>Käyttäjän varausten yhteinen enimmäisaika päivässä (sääntö 16).</summary>
    public TimeSpan DailyQuota { get; private init; }

    /// <summary>Kuinka pitkälle etukäteen voi varata (sääntö 4).</summary>
    public TimeSpan BookingHorizon { get; private init; }

    /// <summary>
    /// Luo varausasetukset. Toteuttaa säännön 5: aikayksikkö jakaa tunnin tasan, vähimmäiskesto ≤ enimmäiskesto ≤ päiväkiintiö,
    /// ja kestot ovat aikayksikön monikertoja.
    /// </summary>
    /// <param name="timeUnit">Aikayksikkö.</param>
    /// <param name="minimumDuration">Vähimmäiskesto.</param>
    /// <param name="maximumDuration">Enimmäiskesto.</param>
    /// <param name="dailyQuota">Päiväkiintiö.</param>
    /// <param name="bookingHorizon">Varaushorisontti.</param>
    /// <returns>Varausasetukset tai sääntövirhe <c>virheelliset-asetukset</c>.</returns>
    public static Result<BookingPolicy> Create(TimeSpan timeUnit, TimeSpan minimumDuration, TimeSpan maximumDuration, TimeSpan dailyQuota, TimeSpan bookingHorizon)
    {
        // Tunnin jakava yksikkö on edellytys sille, että TimeSlot voi tarkistaa rajan UTC-hetkestä.
        if (timeUnit <= TimeSpan.Zero || TimeSpan.FromHours(1).Ticks % timeUnit.Ticks != 0)
        {
            return Invalid("Aikayksikön pitää jakaa tunti tasan (esim. 15 tai 30 min).");
        }

        if (minimumDuration <= TimeSpan.Zero || minimumDuration > maximumDuration || maximumDuration > dailyQuota)
        {
            return Invalid("Vähimmäiskeston pitää olla enintään enimmäiskesto ja enimmäiskeston enintään päiväkiintiö.");
        }

        if (minimumDuration.Ticks % timeUnit.Ticks != 0 || maximumDuration.Ticks % timeUnit.Ticks != 0 || dailyQuota.Ticks % timeUnit.Ticks != 0)
        {
            return Invalid("Kestojen ja päiväkiintiön pitää olla aikayksikön monikertoja.");
        }

        if (bookingHorizon <= TimeSpan.Zero)
        {
            return Invalid("Varaushorisontin pitää olla pidempi kuin nolla.");
        }

        return Result<BookingPolicy>.Ok(new BookingPolicy(timeUnit, minimumDuration, maximumDuration, dailyQuota, bookingHorizon));
    }

    /// <summary>
    /// Tarkistaa varauksen keston. Toteuttaa säännön 3.
    /// </summary>
    /// <param name="slot">Varauksen aikaväli.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>liian-lyhyt</c> tai <c>liian-pitka</c>.</returns>
    public Result CheckDuration(TimeSlot slot)
    {
        if (slot.Duration < MinimumDuration)
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.TooShort,
                $"Varauksen pitää kestää vähintään {DetailFormat.Minutes(MinimumDuration)} min.",
                new Dictionary<string, string> { ["vahimmaiskesto"] = DetailFormat.Minutes(MinimumDuration) }));
        }

        if (slot.Duration > MaximumDuration)
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.TooLong,
                $"Varaus saa kestää enintään {DetailFormat.Minutes(MaximumDuration)} min.",
                new Dictionary<string, string> { ["enimmaiskesto"] = DetailFormat.Minutes(MaximumDuration) }));
        }

        return Result.Ok();
    }

    /// <summary>
    /// Tarkistaa, että väli alkaa aikaisintaan nyt ja enintään varaushorisontin päässä. Toteuttaa säännön 4 varaukselle ja tapahtumalle.
    /// </summary>
    /// <param name="slot">Aikaväli.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>menneisyydessa</c> tai <c>liian-kaukana</c>.</returns>
    public Result CheckWindow(TimeSlot slot, DateTimeOffset now)
    {
        if (slot.Start < now)
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.InThePast,
                "Mennyttä aikaa ei voi varata.",
                new Dictionary<string, string> { ["alku"] = DetailFormat.Instant(slot.Start), ["nyt"] = DetailFormat.Instant(now) }));
        }

        if (slot.Start > now + BookingHorizon)
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.TooFarAhead,
                $"Varata voi enintään {(int)BookingHorizon.TotalDays} päivää etukäteen.",
                new Dictionary<string, string> { ["viimeinenAlku"] = DetailFormat.Instant(now + BookingHorizon) }));
        }

        return Result.Ok();
    }

    /// <summary>
    /// Aikaisin hetki, jolloin varaus voi alkaa: nyt pyöristettynä ylöspäin aikayksikön rajalle. Toteuttaa säännöt 1 ja 4 saatavuudelle
    /// ja Y5:n oletuksen, ettei kesken alkaneeseen aikayksikköön voi varata (havainnot.md). Käyttöliittymä saa tämän rajapinnasta
    /// eikä laske sitä itse (ADR 0010).
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Aikaisin alkuhetki UTC:nä.</returns>
    public DateTimeOffset EarliestStart(DateTimeOffset now)
    {
        // Sama raja kuin TimeSlot.Create: aikayksikön monikerta UTC-tikeissä. Rajalla oleva hetki ei siirry.
        long remainder = now.UtcTicks % TimeUnit.Ticks;
        long ticks = remainder == 0 ? now.UtcTicks : now.UtcTicks - remainder + TimeUnit.Ticks;
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }

    private static Result<BookingPolicy> Invalid(string message) =>
        Result<BookingPolicy>.Fail(new RuleViolation(RuleCodes.InvalidSettings, message));
}
