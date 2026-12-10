namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Kuvan laji (sääntö 30).
/// </summary>
public enum ImageKind
{
    /// <summary>Kuva tilasta; niitä voi olla asetuksen verran.</summary>
    RoomPhoto,

    /// <summary>Pohjapiirros; niitä on enintään yksi.</summary>
    FloorPlan,
}
