using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pelihuone.Domain.Rooms;
using System.Globalization;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Tallentaa pelipisteen sijainnin tekstinä <c>x,y</c>. Puuttuva sijainti on <c>NULL</c>.
/// </summary>
internal sealed class PositionConverter : ValueConverter<Position?, string?>
{
    /// <summary>
    /// Luo muuntimen.
    /// </summary>
    public PositionConverter()
        : base(v => Write(v), v => Read(v))
    {
    }

    private static string? Write(Position? position) =>
        position is null ? null :
        string.Create(CultureInfo.InvariantCulture, $"{position.X},{position.Y}");

    private static Position? Read(string? value)
    {
        if (value is null)
        {
            return null;
        }

        string[] parts = value.Split(',');

        // Tallennettu arvo on luotu Position.Create-metodilla, joten se on kelvollinen.
        return Position.Create(int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture)).Value;
    }
}
