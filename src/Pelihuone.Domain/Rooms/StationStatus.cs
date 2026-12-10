namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Onko pelipiste varattavissa (sääntö 6).
/// </summary>
public enum StationStatus
{
    /// <summary>Käytössä ja varattavissa.</summary>
    InUse,

    /// <summary>Huollossa. Ei varattavissa, mutta palaa käyttöön.</summary>
    Maintenance,

    /// <summary>Poistettu pysyvästi. Ei palaa käyttöön.</summary>
    Removed,
}
