using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Events;

/// <summary>
/// Tapahtuma: adminin järjestämä tilaisuus, joka varaa koko huoneen (ADR 0001). Ei <c>Event</c> (kielto 10).
/// </summary>
public sealed class RoomEvent
{
    private RoomEvent(Guid id, string name, string description, TimeSlot slot, Guid organizerId, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Description = description;
        Slot = slot;
        OrganizerId = organizerId;
        CreatedAt = createdAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private RoomEvent()
    {
        Name = null!;
        Description = null!;
        Slot = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Nimi, esim. "Turnaus".</summary>
    public string Name { get; private set; }

    /// <summary>Kuvaus; voi olla tyhjä.</summary>
    public string Description { get; private set; }

    /// <summary>Aikaväli.</summary>
    public TimeSlot Slot { get; private set; }

    /// <summary>Järjestäjän (adminin) tunniste.</summary>
    public Guid OrganizerId { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Perumishetki tai <c>null</c>.</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Perujan tunniste tai <c>null</c>.</summary>
    public Guid? CancelledBy { get; private set; }

    /// <summary>Tosi, kun tapahtumaa ei ole peruttu. Vain voimassa oleva tapahtuma estää varaukset (sääntö 15).</summary>
    public bool IsActive => CancelledAt is null;

    /// <summary>
    /// Luo tapahtuman. Toteuttaa säännön 13: aikaväli noudattaa sääntöjä 1 (aikavälin luonnissa), 2 ja 4,
    /// mutta enimmäiskesto ei koske tapahtumaa.
    /// </summary>
    /// <param name="name">Nimi, 1–100 merkkiä.</param>
    /// <param name="description">Kuvaus; <c>null</c> on tyhjä.</param>
    /// <param name="slot">Aikaväli.</param>
    /// <param name="organizerId">Järjestäjä.</param>
    /// <param name="room">Pelihuone.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Tapahtuma tai ensimmäisen hylkäävän säännön virhe.</returns>
    public static Result<RoomEvent> Create(string name, string? description, TimeSlot slot, Guid organizerId, GameRoom room, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            return Result<RoomEvent>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Tapahtuman nimi on 1–100 merkkiä."));
        }

        Result open = room.IsOpen(slot);
        if (open.IsFailure)
        {
            return Result<RoomEvent>.Fail(open.Violation);
        }

        Result window = room.Policy.CheckWindow(slot, now);
        if (window.IsFailure)
        {
            return Result<RoomEvent>.Fail(window.Violation);
        }

        return Result<RoomEvent>.Ok(new RoomEvent(Guid.NewGuid(), name.Trim(), description?.Trim() ?? string.Empty, slot, organizerId, now));
    }

    /// <summary>
    /// Peruu tapahtuman. Toteuttaa säännön 13: vain ennen alkua. Tapahtuman perumat varaukset eivät palaa voimaan.
    /// </summary>
    /// <param name="by">Perujan tunniste.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>jo-peruttu</c> tai <c>jo-alkanut</c>.</returns>
    public Result Cancel(Guid by, DateTimeOffset now)
    {
        Result cancellable = CanCancel(now);
        if (cancellable.IsFailure)
        {
            return cancellable;
        }

        CancelledAt = now;
        CancelledBy = by;
        return Result.Ok();
    }

    /// <summary>
    /// Kertoo muuttamatta mitään, voiko tapahtuman vielä perua (sääntö 13). <see cref="Cancel(Guid, DateTimeOffset)"/> käyttää samaa
    /// tarkistusta, joten sallitut toiminnot (ADR 0010) eivät eroa siitä. Rooli (sääntö 20) tarkistetaan Applicationissa.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>jo-peruttu</c> tai <c>jo-alkanut</c>.</returns>
    public Result CanCancel(DateTimeOffset now)
    {
        if (!IsActive)
        {
            return Result.Fail(new RuleViolation(RuleCodes.AlreadyCancelled, "Tapahtuma on jo peruttu."));
        }

        if (Slot.HasStartedAt(now))
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.AlreadyStarted,
                "Alkanutta tapahtumaa ei voi perua.",
                new Dictionary<string, string> { ["alku"] = DetailFormat.Instant(Slot.Start) }));
        }

        return Result.Ok();
    }
}
