using Pelihuone.Application.Availability;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Säännöt 14, 15, 16, 17 ja 19 tässä järjestyksessä. Yhteiset varaukselle, siirrolle ja pidennykselle; siirrossa ja pidennyksessä
/// varaus ei ole päällekkäinen itsensä kanssa (spec 004 kriteeri 4).
/// </summary>
internal sealed class BookingRules
{
    private readonly IBookingRepository _bookings;
    private readonly IRoomEventRepository _roomEvents;
    private readonly ISuspensionRepository _suspensions;

    /// <summary>
    /// Luo säännöt.
    /// </summary>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="suspensions">Estot.</param>
    internal BookingRules(IBookingRepository bookings, IRoomEventRepository roomEvents, ISuspensionRepository suspensions)
    {
        _bookings = bookings;
        _roomEvents = roomEvents;
        _suspensions = suspensions;
    }

    /// <summary>
    /// Tarkistaa ehdokkaan muita varauksia, tapahtumia ja estoja vasten.
    /// </summary>
    /// <param name="candidate">Uusi varaus tai siirretyn varauksen uusi muoto (säännöt 1–7 on jo tarkistettu).</param>
    /// <param name="replacing">Siirrettävän varauksen tunniste, jota ei lasketa, tai <c>null</c>.</param>
    /// <param name="room">Pelihuone.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Onnistuminen tai ensimmäisen hylkäävän säännön virhe.</returns>
    internal async Task<Result> CheckAsync(Booking candidate, Guid? replacing, GameRoom room, DateTimeOffset now, CancellationToken cancellationToken)
    {
        TimeSlot slot = candidate.Slot;
        bool Counts(Booking b) => b.Id != replacing && b.IsActive(now) && b.Slot.Overlaps(slot);

        // Sääntö 14: samalla pisteellä ei ole päällekkäistä voimassa olevaa varausta.
        Booking? overlapping = (await _bookings.FindActiveForStationAsync(candidate.StationCode, slot, cancellationToken)).FirstOrDefault(Counts);
        if (overlapping is not null)
        {
            return Result.Fail(new RuleViolation(RuleCodes.OverlappingBooking, $"{candidate.StationCode} on jo varattu osaksi tästä ajasta.", Details(candidate.StationCode, overlapping.Slot)));
        }

        // Sääntö 15: tapahtuman aikana ei ole yksittäisvarauksia.
        RoomEvent? roomEvent = (await _roomEvents.FindActiveOverlappingAsync(slot.Start, slot.End, cancellationToken)).FirstOrDefault(e => e.IsActive && e.Slot.Overlaps(slot));
        if (roomEvent is not null)
        {
            Dictionary<string, string> details = Details(candidate.StationCode, roomEvent.Slot);
            details["tapahtuma"] = roomEvent.Name;
            return Result.Fail(new RuleViolation(RuleCodes.RoomEventInProgress, $"Tila on varattu tapahtumalle \"{roomEvent.Name}\".", details));
        }

        // Sääntö 16: päivän käytetty aika lasketaan aikavälien unionina.
        (DateTimeOffset dayStart, DateTimeOffset dayEnd) = room.DayBounds(room.LocalDate(slot.Start));
        List<TimeSlot> own = (await _bookings.FindActiveForUserAsync(candidate.UserId, dayStart, dayEnd, cancellationToken))
            .Where(b => b.Id != replacing && b.IsActive(now))
            .Select(b => b.Slot)
            .ToList();
        TimeSpan usedBefore = UsedTime.Within(own, dayStart, dayEnd);
        if (UsedTime.Within([.. own, slot], dayStart, dayEnd) > room.Policy.DailyQuota)
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.DailyQuotaFull,
                $"Päivän varausaika ylittyisi. Käytetty {DetailFormat.Minutes(usedBefore)} min, kiintiö {DetailFormat.Minutes(room.Policy.DailyQuota)} min.",
                new Dictionary<string, string> { ["kaytetty"] = DetailFormat.Minutes(usedBefore), ["kiintio"] = DetailFormat.Minutes(room.Policy.DailyQuota) }));
        }

        // Sääntö 17: yhteistä TV:tä käyttää kerrallaan vain yksi.
        if (candidate.UsesSharedTv)
        {
            Booking? tv = (await _bookings.FindActiveUsingSharedTvAsync(slot, cancellationToken)).FirstOrDefault(b => Counts(b) && b.UsesSharedTv);
            if (tv is not null)
            {
                return Result.Fail(new RuleViolation(RuleCodes.TvTaken, $"Yhteinen TV on varattu pisteelle {tv.StationCode} osaksi tästä ajasta.", Details(tv.StationCode, tv.Slot)));
            }
        }

        // Sääntö 19: estetty ei varaa eston aikana eikä eston ajalle.
        Suspension? suspension = (await _suspensions.FindCurrentForUserAsync(candidate.UserId, now, cancellationToken)).FirstOrDefault(s => s.IsActiveAt(now) || s.Overlaps(slot));
        if (suspension is not null)
        {
            return Result.Fail(new RuleViolation(RuleCodes.UserSuspended, "Varaaminen on estetty.", new Dictionary<string, string> { ["estoPaattyy"] = DetailFormat.Instant(suspension.End) }));
        }

        return Result.Ok();
    }

    private static Dictionary<string, string> Details(string stationCode, TimeSlot slot) => new()
    {
        ["pelipiste"] = stationCode,
        ["alku"] = DetailFormat.Instant(slot.Start),
        ["loppu"] = DetailFormat.Instant(slot.End),
    };
}
