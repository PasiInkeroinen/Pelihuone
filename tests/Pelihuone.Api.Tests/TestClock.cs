using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Kiinteä ja siirrettävä kello, joka korvaa koneen kellon API-testeissä (kielto 5).
/// </summary>
public sealed class TestClock : IClock
{
    private DateTimeOffset _now = Times.Monday(8);

    /// <inheritdoc />
    public DateTimeOffset Now() => _now;

    /// <summary>
    /// Siirtää kellon hetkeen.
    /// </summary>
    /// <param name="now">Uusi hetki.</param>
    public void Set(DateTimeOffset now) => _now = now;
}
