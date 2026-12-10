using Pelihuone.Domain.Bookings;

namespace Pelihuone.Application.Availability;

/// <summary>
/// Käytetyn ajan laskenta aikavälien unionina (sääntö 16). Kaksi päällekkäistä varausta eri pisteille kuluttaa yhteisen ajan kerran.
/// </summary>
internal static class UsedTime
{
    /// <summary>
    /// Laskee välien unionin pituuden rajattuna väliin [<paramref name="from"/>, <paramref name="to"/>).
    /// </summary>
    /// <param name="slots">Aikavälit.</param>
    /// <param name="from">Rajauksen alku, esim. päivän alku.</param>
    /// <param name="to">Rajauksen loppu, esim. seuraavan päivän alku.</param>
    /// <returns>Unionin pituus.</returns>
    internal static TimeSpan Within(IEnumerable<TimeSlot> slots, DateTimeOffset from, DateTimeOffset to)
    {
        List<(DateTimeOffset Start, DateTimeOffset End)> clipped = slots
            .Select(s => (Start: s.Start > from ? s.Start : from, End: s.End < to ? s.End : to))
            .Where(s => s.Start < s.End)
            .OrderBy(s => s.Start)
            .ToList();

        TimeSpan total = TimeSpan.Zero;
        DateTimeOffset? currentStart = null;
        DateTimeOffset currentEnd = DateTimeOffset.MinValue;
        foreach ((DateTimeOffset start, DateTimeOffset end) in clipped)
        {
            // Alkaako uusi yhtenäinen jakso vai jatkuuko edellinen.
            if (currentStart is null || start > currentEnd)
            {
                if (currentStart is not null)
                {
                    total += currentEnd - currentStart.Value;
                }

                currentStart = start;
                currentEnd = end;
            }
            else if (end > currentEnd)
            {
                currentEnd = end;
            }
        }

        if (currentStart is not null)
        {
            total += currentEnd - currentStart.Value;
        }

        return total;
    }
}
