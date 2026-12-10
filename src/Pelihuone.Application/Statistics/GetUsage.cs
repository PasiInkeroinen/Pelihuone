using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Statistics;

/// <summary>
/// Laskee käyttöasteen (spec 012). Toteuttaa säännön 29: jakso enintään asetuksen pituinen, pisteittäin ja päivittäin voimassa
/// olevien varausten aika aukioloajan sisällä jaettuna aukioloajalla, tapahtumat erikseen, vain admin. Ei tallenneta (kielto 6).
/// </summary>
public sealed class GetUsage
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IRoomEventRepository _roomEvents;
    private readonly ISystemSettings _settings;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone ja pisteet.</param>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="roomEvents">Tapahtumat.</param>
    /// <param name="settings">Jakson enimmäispituus.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public GetUsage(IRoomRepository rooms, IBookingRepository bookings, IRoomEventRepository roomEvents, ISystemSettings settings, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _bookings = bookings;
        _roomEvents = roomEvents;
        _settings = settings;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Laskee käyttöasteen jaksolle.
    /// </summary>
    /// <param name="query">Jakso.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Käyttöaste tai sääntövirhe.</returns>
    public async Task<Result<UsageView>> Execute(GetUsageQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Result<UsageView>.Fail(adminId.Violation);
        }

        int days = query.To.DayNumber - query.From.DayNumber + 1;
        if (days < 1 || days > _settings.UsagePeriodMaxDays)
        {
            return Result<UsageView>.Fail(new RuleViolation(
                RuleCodes.InvalidTimeSlot,
                $"Jakso on 1–{_settings.UsagePeriodMaxDays} päivää, ja loppu on alun jälkeen.",
                new Dictionary<string, string> { ["enimmaispituus"] = _settings.UsagePeriodMaxDays.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
        }

        DateTimeOffset now = _clock.Now();
        GameRoom room = await _rooms.GetRoomAsync(cancellationToken);
        IReadOnlyList<GamingStation> stations = await _rooms.ListStationsAsync(cancellationToken);
        DateTimeOffset periodStart = room.DayBounds(query.From).Start;
        DateTimeOffset periodEnd = room.DayBounds(query.To).End;
        List<Booking> bookings = (await _bookings.FindActiveOverlappingAsync(periodStart, periodEnd, cancellationToken)).Where(b => b.IsActive(now)).ToList();
        IReadOnlyList<Booking> cancelled = await _bookings.FindCancelledOverlappingAsync(periodStart, periodEnd, cancellationToken);
        List<RoomEvent> roomEvents = (await _roomEvents.FindActiveOverlappingAsync(periodStart, periodEnd, cancellationToken)).Where(e => e.IsActive).ToList();

        Dictionary<string, TimeSpan> bookedByStation = stations.ToDictionary(s => s.Code, _ => TimeSpan.Zero, StringComparer.Ordinal);
        List<DayUsage> dayUsages = [];
        TimeSpan openTotal = TimeSpan.Zero;
        TimeSpan roomEventTotal = TimeSpan.Zero;
        for (DateOnly day = query.From; day <= query.To; day = day.AddDays(1))
        {
            // Vain aukioloaika lasketaan: varaus ja tapahtuma ovat aina sen sisällä (sääntö 2), mutta aukiolo voi muuttua jälkikäteen.
            (DateTimeOffset Opens, DateTimeOffset Closes)? open = room.OpenPeriod(day);
            TimeSpan openToday = open is null ? TimeSpan.Zero : open.Value.Closes - open.Value.Opens;
            TimeSpan bookedToday = TimeSpan.Zero;
            if (open is not null)
            {
                foreach (Booking booking in bookings)
                {
                    TimeSpan overlap = Overlap(booking.Slot.Start, booking.Slot.End, open.Value.Opens, open.Value.Closes);
                    if (overlap > TimeSpan.Zero && bookedByStation.ContainsKey(booking.StationCode))
                    {
                        bookedByStation[booking.StationCode] += overlap;
                        bookedToday += overlap;
                    }
                }

                roomEventTotal += roomEvents.Aggregate(TimeSpan.Zero, (sum, e) => sum + Overlap(e.Slot.Start, e.Slot.End, open.Value.Opens, open.Value.Closes));
            }

            openTotal += openToday;
            dayUsages.Add(new DayUsage(day, bookedToday, openToday, Percent(bookedToday, openToday * stations.Count)));
        }

        List<StationUsage> stationUsages = stations
            .Select(s => new StationUsage(s.Code, bookedByStation[s.Code], openTotal, Percent(bookedByStation[s.Code], openTotal)))
            .ToList();
        Dictionary<CancellationReason, int> cancelledByReason = Enum.GetValues<CancellationReason>()
            .ToDictionary(reason => reason, reason => cancelled.Count(b => b.CancellationReason == reason));

        return Result<UsageView>.Ok(new UsageView(query.From, query.To, stationUsages, dayUsages, bookings.Count, cancelledByReason, roomEventTotal));
    }

    private static TimeSpan Overlap(DateTimeOffset start, DateTimeOffset end, DateTimeOffset windowStart, DateTimeOffset windowEnd)
    {
        DateTimeOffset from = start > windowStart ? start : windowStart;
        DateTimeOffset to = end < windowEnd ? end : windowEnd;
        return to > from ? to - from : TimeSpan.Zero;
    }

    private static decimal? Percent(TimeSpan part, TimeSpan whole) =>
        whole <= TimeSpan.Zero ? null : Math.Round((decimal)part.Ticks * 100m / whole.Ticks, 1, MidpointRounding.AwayFromZero);
}
