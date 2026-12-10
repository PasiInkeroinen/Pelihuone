namespace Pelihuone.Domain.Ports;

/// <summary>
/// Järjestelmän asetukset, jotka eivät ole pelihuoneen varausasetuksia. Oletukset ovat vain <c>appsettings.json</c>-tiedostossa (kielto 9).
/// </summary>
public interface ISystemSettings
{
    /// <summary>Sähköpostidomainit, joilla saa kirjautua, esim. <c>edu.xamk.fi</c> (sääntö 22).</summary>
    IReadOnlyList<string> AllowedDomains { get; }

    /// <summary>Kirjautumiskoodin voimassaoloaika (sääntö 22).</summary>
    TimeSpan LoginCodeValidity { get; }

    /// <summary>Kuinka monta koodia samaan osoitteeseen saa pyytää <see cref="LoginCodeRequestWindow"/>-ajan sisällä (sääntö 22).</summary>
    int LoginCodeRequestLimit { get; }

    /// <summary>Pyyntörajan aikaikkuna (sääntö 22).</summary>
    TimeSpan LoginCodeRequestWindow { get; }

    /// <summary>Väärien yritysten määrä, jonka jälkeen koodi mitätöityy (sääntö 22).</summary>
    int LoginCodeMaxAttempts { get; }

    /// <summary>Laiteistunnon vanhenemisaika käyttämättömänä (sääntö 23).</summary>
    TimeSpan SessionExpiry { get; }

    /// <summary>Ilmoituksen lähetysyritysten enimmäismäärä ennen tilaa epäonnistunut (sääntö 28).</summary>
    int NotificationMaxAttempts { get; }

    /// <summary>Kuinka monta vastaanottajaa yhdessä piilokopioviestissä on enintään (ADR 0007).</summary>
    int NotificationBatchSize { get; }

    /// <summary>Kuinka monelle vastaanottajalle yksi pyyntö lähettää enintään (ADR 0007).</summary>
    int NotificationSendLimit { get; }

    /// <summary>Käyttöasteen jakson enimmäispituus päivinä (sääntö 29).</summary>
    int UsagePeriodMaxDays { get; }

    /// <summary>Kuvan enimmäiskoko tavuina (sääntö 30).</summary>
    long ImageMaxBytes { get; }

    /// <summary>Kuvia tilasta enintään; pohjapiirros ei kuulu rajaan (sääntö 30).</summary>
    int RoomPhotosMax { get; }
}
