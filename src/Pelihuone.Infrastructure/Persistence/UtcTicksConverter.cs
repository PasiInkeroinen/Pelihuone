using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Tallentaa hetken UTC-tickeinä. SQLite vertaa ja järjestää kokonaislukuja oikein, mutta ei <see cref="DateTimeOffset"/>-tekstiä
/// (säännöt 14–18 vertaavat hetkiä kyselyssä).
/// </summary>
internal sealed class UtcTicksConverter : ValueConverter<DateTimeOffset, long>
{
    /// <summary>
    /// Luo muuntimen.
    /// </summary>
    public UtcTicksConverter()
        : base(v => v.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero))
    {
    }
}
