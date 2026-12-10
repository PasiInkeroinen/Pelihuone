using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Pelipisteen paikka huoneessa ruudukossa. Tieto pohjapiirrosta varten; säännöt eivät käytä sitä.
/// </summary>
public sealed record Position
{
    private Position(int x, int y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Sarake vasemmalta, alkaa nollasta.</summary>
    public int X { get; }

    /// <summary>Rivi ylhäältä, alkaa nollasta.</summary>
    public int Y { get; }

    /// <summary>
    /// Luo sijainnin.
    /// </summary>
    /// <param name="x">Sarake, vähintään 0.</param>
    /// <param name="y">Rivi, vähintään 0.</param>
    /// <returns>Sijainti tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<Position> Create(int x, int y)
    {
        if (x < 0 || y < 0)
        {
            return Result<Position>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Sijainnin pitää olla huoneen sisällä."));
        }

        return Result<Position>.Ok(new Position(x, y));
    }
}
