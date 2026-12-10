namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Pelipisteen alusta (domain.md, Sanasto).
/// </summary>
public enum Platform
{
    /// <summary>Pelitietokone.</summary>
    Pc,

    /// <summary>PlayStation 5. Käyttää aina yhteistä TV:tä (sääntö 7).</summary>
    PlayStation5,

    /// <summary>Nintendo Switch. Käyttää yhteistä TV:tä vain TV-tilassa (sääntö 7).</summary>
    NintendoSwitch,
}
