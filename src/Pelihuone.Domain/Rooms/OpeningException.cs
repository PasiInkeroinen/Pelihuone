using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Poikkeuspäivä: tila on suljettu (loma, pyhä) tai sillä on poikkeava aukioloaika. Ohittaa viikonpäivän ajan (sääntö 2).
/// </summary>
public sealed record OpeningException
{
    private OpeningException(DateOnly day, TimeOnly? opens, TimeOnly? closes)
    {
        Day = day;
        Opens = opens;
        Closes = closes;
    }

    /// <summary>Pelihuoneen paikallinen päivä.</summary>
    public DateOnly Day { get; private init; }

    /// <summary>Avausaika tai <c>null</c>, jos päivä on suljettu.</summary>
    public TimeOnly? Opens { get; private init; }

    /// <summary>Sulkemisaika tai <c>null</c>, jos päivä on suljettu.</summary>
    public TimeOnly? Closes { get; private init; }

    /// <summary>Tosi, kun tila on koko päivän suljettu.</summary>
    public bool IsClosed => Opens is null;

    /// <summary>
    /// Luo poikkeuspäivän. Ilman aikoja päivä on suljettu; ajoilla avaus on ennen sulkemista.
    /// </summary>
    /// <param name="day">Päivä.</param>
    /// <param name="opens">Avausaika tai <c>null</c>.</param>
    /// <param name="closes">Sulkemisaika tai <c>null</c>.</param>
    /// <returns>Poikkeuspäivä tai sääntövirhe <c>virheelliset-asetukset</c>.</returns>
    public static Result<OpeningException> Create(DateOnly day, TimeOnly? opens, TimeOnly? closes)
    {
        if (opens is null != closes is null)
        {
            return Result<OpeningException>.Fail(new RuleViolation(RuleCodes.InvalidSettings, "Poikkeuspäivällä on joko sekä avaus- että sulkemisaika tai ei kumpaakaan."));
        }

        if (opens is not null && closes is not null && opens.Value >= closes.Value)
        {
            return Result<OpeningException>.Fail(new RuleViolation(RuleCodes.InvalidSettings, "Poikkeuspäivän avauksen pitää olla ennen sulkemista."));
        }

        return Result<OpeningException>.Ok(new OpeningException(day, opens, closes));
    }
}
