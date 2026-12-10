using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Pelipiste vastausta varten.
/// </summary>
/// <param name="Code">Tunnus.</param>
/// <param name="Platform">Alusta.</param>
/// <param name="Status">Tila.</param>
/// <param name="X">Sarake tai <c>null</c>.</param>
/// <param name="Y">Rivi tai <c>null</c>.</param>
public sealed record StationView(string Code, Platform Platform, StationStatus Status, int? X, int? Y)
{
    /// <summary>
    /// Muodostaa näkymän.
    /// </summary>
    /// <param name="station">Pelipiste.</param>
    /// <returns>Näkymä.</returns>
    public static StationView From(GamingStation station) =>
        new(station.Code, station.Platform, station.Status, station.Position?.X, station.Position?.Y);
}
