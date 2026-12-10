using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Users;

/// <summary>
/// Esto: adminin asettama aikaväli, jonka ajan käyttäjä ei saa varata (sääntö 19).
/// Päättyy, kun nyt-hetki ohittaa lopun; ajastinta ei ole (kielto 7).
/// </summary>
public sealed class Suspension
{
    private Suspension(Guid id, Guid userId, DateTimeOffset start, DateTimeOffset end, string reason, Guid createdBy, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        Start = start;
        End = end;
        Reason = reason;
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private Suspension()
    {
        Reason = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Estetty käyttäjä.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Eston alku UTC:nä.</summary>
    public DateTimeOffset Start { get; private set; }

    /// <summary>Eston loppu UTC:nä. Ei kuulu estoon.</summary>
    public DateTimeOffset End { get; private set; }

    /// <summary>Syy asiakkaan sanoin.</summary>
    public string Reason { get; private set; }

    /// <summary>Eston asettanut admin.</summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Poistohetki tai <c>null</c>.</summary>
    public DateTimeOffset? LiftedAt { get; private set; }

    /// <summary>
    /// Luo eston. Alku on ennen loppua, ja loppu on tulevaisuudessa.
    /// </summary>
    /// <param name="userId">Estettävä käyttäjä.</param>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <param name="reason">Syy; <c>null</c> on tyhjä.</param>
    /// <param name="createdBy">Admin.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Esto tai sääntövirhe <c>virheellinen-aikavali</c>.</returns>
    public static Result<Suspension> Create(Guid userId, DateTimeOffset start, DateTimeOffset end, string? reason, Guid createdBy, DateTimeOffset now)
    {
        if (end <= start || end <= now)
        {
            return Result<Suspension>.Fail(new RuleViolation(RuleCodes.InvalidTimeSlot, "Eston lopun pitää olla alun jälkeen ja tulevaisuudessa."));
        }

        return Result<Suspension>.Ok(new Suspension(Guid.NewGuid(), userId, start.ToUniversalTime(), end.ToUniversalTime(), reason?.Trim() ?? string.Empty, createdBy, now));
    }

    /// <summary>
    /// Kertoo, onko esto voimassa hetkellä nyt (sääntö 19).
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Tosi, jos estoa ei ole poistettu ja alku ≤ nyt &lt; loppu.</returns>
    public bool IsActiveAt(DateTimeOffset now) =>
        LiftedAt is null && Start <= now && now < End;

    /// <summary>
    /// Kertoo, osuuko voimassa oleva esto aikaväliin (sääntö 19: eston ajalle ei voi varata).
    /// </summary>
    /// <param name="slot">Aikaväli.</param>
    /// <returns>Tosi, jos estoa ei ole poistettu ja se on päällekkäin välin kanssa.</returns>
    public bool Overlaps(TimeSlot slot) =>
        LiftedAt is null && Start < slot.End && slot.Start < End;

    /// <summary>
    /// Poistaa eston ennen sen loppua.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>, jos esto on jo poistettu tai päättynyt.</returns>
    public Result Lift(DateTimeOffset now)
    {
        if (LiftedAt is not null || now >= End)
        {
            return Result.Fail(new RuleViolation(RuleCodes.InvalidValue, "Esto on jo poistettu tai päättynyt."));
        }

        LiftedAt = now;
        return Result.Ok();
    }
}
