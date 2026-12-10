using Pelihuone.Domain.Ports;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Spec 005:n lähtötilan asetukset. Oletusarvot ovat vain täällä ja <c>appsettings.json</c>:ssa (kielto 9).
/// </summary>
internal sealed class FakeSystemSettings : ISystemSettings
{
    /// <inheritdoc />
    public IReadOnlyList<string> AllowedDomains { get; } = ["edu.xamk.fi", "xamk.fi"];

    /// <inheritdoc />
    public TimeSpan LoginCodeValidity { get; } = TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public int LoginCodeRequestLimit { get; } = 3;

    /// <inheritdoc />
    public TimeSpan LoginCodeRequestWindow { get; } = TimeSpan.FromMinutes(15);

    /// <inheritdoc />
    public int LoginCodeMaxAttempts { get; } = 5;

    /// <inheritdoc />
    public TimeSpan SessionExpiry { get; } = TimeSpan.FromHours(24);

    /// <inheritdoc />
    public int NotificationMaxAttempts { get; set; } = 3;

    /// <inheritdoc />
    public int NotificationBatchSize { get; set; } = 50;

    /// <inheritdoc />
    public int NotificationSendLimit { get; set; } = 500;

    /// <inheritdoc />
    public int UsagePeriodMaxDays { get; set; } = 92;

    /// <inheritdoc />
    public long ImageMaxBytes { get; set; } = 5 * 1024 * 1024;

    /// <inheritdoc />
    public int RoomPhotosMax { get; set; } = 10;
}
