using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Kiinteä ja siirrettävä kello (kielto 5). Testi siirtää aikaa ilman odottamista.
/// </summary>
internal sealed class FixedClock : IClock
{
    private DateTimeOffset _now;

    /// <summary>
    /// Luo kellon.
    /// </summary>
    /// <param name="now">Alkuhetki.</param>
    internal FixedClock(DateTimeOffset now)
    {
        _now = now;
    }

    /// <inheritdoc />
    public DateTimeOffset Now() => _now;

    /// <summary>
    /// Siirtää kellon hetkeen.
    /// </summary>
    /// <param name="now">Uusi hetki.</param>
    internal void Set(DateTimeOffset now) => _now = now;
}
