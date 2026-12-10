using Pelihuone.Domain.Ports;

namespace Pelihuone.Infrastructure.Auth;

/// <summary>
/// Järjestelmän asetukset konfiguraatiosta. Oletusarvot ovat vain <c>appsettings.json</c>-tiedostossa (kielto 9).
/// </summary>
public sealed class ConfiguredSystemSettings : ISystemSettings
{
    /// <inheritdoc />
    public IReadOnlyList<string> AllowedDomains { get; init; } = [];

    /// <inheritdoc />
    public TimeSpan LoginCodeValidity { get; init; }

    /// <inheritdoc />
    public int LoginCodeRequestLimit { get; init; }

    /// <inheritdoc />
    public TimeSpan LoginCodeRequestWindow { get; init; }

    /// <inheritdoc />
    public int LoginCodeMaxAttempts { get; init; }

    /// <inheritdoc />
    public TimeSpan SessionExpiry { get; init; }

    /// <inheritdoc />
    public int NotificationMaxAttempts { get; init; }

    /// <inheritdoc />
    public int NotificationBatchSize { get; init; }

    /// <inheritdoc />
    public int NotificationSendLimit { get; init; }

    /// <inheritdoc />
    public int UsagePeriodMaxDays { get; init; }

    /// <inheritdoc />
    public long ImageMaxBytes { get; init; }

    /// <inheritdoc />
    public int RoomPhotosMax { get; init; }
}
