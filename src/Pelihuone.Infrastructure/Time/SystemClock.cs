using Pelihuone.Domain.Shared;

namespace Pelihuone.Infrastructure.Time;

/// <summary>
/// Koneen kello. Ainoa paikka, jossa järjestelmän kelloa luetaan (kielto 5). Singleton, koska sillä ei ole tilaa.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTimeOffset Now() => DateTimeOffset.UtcNow;
}
