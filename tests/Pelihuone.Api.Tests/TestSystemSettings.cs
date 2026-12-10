using Pelihuone.Domain.Ports;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Konfiguraation asetukset, joista kriteeri voi vaihtaa yksittäisen arvon ajon aikana ilman uudelleenkäännöstä (kielto 9).
/// Muut arvot tulevat <c>appsettings.json</c>:sta sellaisinaan.
/// </summary>
public sealed class TestSystemSettings : ISystemSettings
{
    private ISystemSettings? _configured;

    /// <summary>Ilmoitusten piilokopioryhmän koko tai <c>null</c> konfiguraation arvolle.</summary>
    public int? NotificationBatchSizeOverride { get; set; }

    /// <summary>Ilmoitusten lähetysraja tai <c>null</c> konfiguraation arvolle.</summary>
    public int? NotificationSendLimitOverride { get; set; }

    /// <summary>Käyttöasteen jakson enimmäispituus tai <c>null</c> konfiguraation arvolle.</summary>
    public int? UsagePeriodMaxDaysOverride { get; set; }

    /// <summary>Kuvan enimmäiskoko tai <c>null</c> konfiguraation arvolle.</summary>
    public long? ImageMaxBytesOverride { get; set; }

    /// <inheritdoc />
    public IReadOnlyList<string> AllowedDomains => Configured.AllowedDomains;

    /// <inheritdoc />
    public TimeSpan LoginCodeValidity => Configured.LoginCodeValidity;

    /// <inheritdoc />
    public int LoginCodeRequestLimit => Configured.LoginCodeRequestLimit;

    /// <inheritdoc />
    public TimeSpan LoginCodeRequestWindow => Configured.LoginCodeRequestWindow;

    /// <inheritdoc />
    public int LoginCodeMaxAttempts => Configured.LoginCodeMaxAttempts;

    /// <inheritdoc />
    public TimeSpan SessionExpiry => Configured.SessionExpiry;

    /// <inheritdoc />
    public int NotificationMaxAttempts => Configured.NotificationMaxAttempts;

    /// <inheritdoc />
    public int NotificationBatchSize => NotificationBatchSizeOverride ?? Configured.NotificationBatchSize;

    /// <inheritdoc />
    public int NotificationSendLimit => NotificationSendLimitOverride ?? Configured.NotificationSendLimit;

    /// <inheritdoc />
    public int UsagePeriodMaxDays => UsagePeriodMaxDaysOverride ?? Configured.UsagePeriodMaxDays;

    /// <inheritdoc />
    public long ImageMaxBytes => ImageMaxBytesOverride ?? Configured.ImageMaxBytes;

    /// <inheritdoc />
    public int RoomPhotosMax => Configured.RoomPhotosMax;

    private ISystemSettings Configured => _configured ?? throw new InvalidOperationException("Asetuksia ei ole vielä luettu konfiguraatiosta.");

    /// <summary>
    /// Kytkee konfiguraatiosta luetut asetukset (isännän käynnistyksessä).
    /// </summary>
    /// <param name="configured">Sovelluksen omat asetukset.</param>
    /// <returns>Tämä olio.</returns>
    public TestSystemSettings Wrap(ISystemSettings configured)
    {
        _configured = configured;
        return this;
    }

    /// <summary>
    /// Palauttaa konfiguraation arvot (lähtötila).
    /// </summary>
    public void Reset()
    {
        NotificationBatchSizeOverride = null;
        NotificationSendLimitOverride = null;
        UsagePeriodMaxDaysOverride = null;
        ImageMaxBytesOverride = null;
    }
}
