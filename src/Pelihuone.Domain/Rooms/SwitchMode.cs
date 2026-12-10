namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Switch-varauksen käyttötapa (sääntö 7, ADR 0001).
/// </summary>
public enum SwitchMode
{
    /// <summary>Pelataan yhteisellä TV:llä. Varaa TV:n (sääntö 17).</summary>
    Tv,

    /// <summary>Pelataan käsikonsolina. Ei varaa TV:tä.</summary>
    Handheld,
}
