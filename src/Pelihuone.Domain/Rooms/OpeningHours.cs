using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Viikonpäiväkohtaiset aukioloajat paikallisena kellonaikana. Päivä, jota ei ole listassa, on suljettu (sääntö 2).
/// </summary>
public sealed record OpeningHours
{
    private readonly IReadOnlyDictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> _days;

    private OpeningHours(IReadOnlyDictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> days)
    {
        _days = days;
    }

    /// <summary>Avoimet viikonpäivät ja niiden avaus- ja sulkemisaika.</summary>
    public IReadOnlyDictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> Days => _days;

    /// <summary>
    /// Luo aukioloajat. Jokaisena avoimena päivänä avaus on ennen sulkemista.
    /// </summary>
    /// <param name="days">Avoimet viikonpäivät ja niiden ajat. Puuttuva päivä on suljettu.</param>
    /// <returns>Aukioloajat tai sääntövirhe <c>virheelliset-asetukset</c>.</returns>
    public static Result<OpeningHours> Create(IReadOnlyDictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> days)
    {
        foreach (KeyValuePair<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> day in days)
        {
            if (day.Value.Opens >= day.Value.Closes)
            {
                return Result<OpeningHours>.Fail(new RuleViolation(
                    RuleCodes.InvalidSettings,
                    "Aukioloajan avauksen pitää olla ennen sulkemista.",
                    new Dictionary<string, string> { ["viikonpaiva"] = DetailFormat.Weekday(day.Key) }));
            }
        }

        return Result<OpeningHours>.Ok(new OpeningHours(new Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)>(days)));
    }

    /// <summary>
    /// Hakee viikonpäivän aukioloajan.
    /// </summary>
    /// <param name="day">Viikonpäivä.</param>
    /// <param name="opens">Avausaika, jos päivä on avoin.</param>
    /// <param name="closes">Sulkemisaika, jos päivä on avoin.</param>
    /// <returns>Tosi, jos tila on auki sinä viikonpäivänä.</returns>
    public bool TryGetHours(DayOfWeek day, out TimeOnly opens, out TimeOnly closes)
    {
        if (_days.TryGetValue(day, out (TimeOnly Opens, TimeOnly Closes) hours))
        {
            opens = hours.Opens;
            closes = hours.Closes;
            return true;
        }

        opens = default;
        closes = default;
        return false;
    }
}
