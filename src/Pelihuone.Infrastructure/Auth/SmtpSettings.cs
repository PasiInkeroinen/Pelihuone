namespace Pelihuone.Infrastructure.Auth;

/// <summary>
/// SMTP-asetukset konfiguraatiosta (osio <c>Pelihuone:Smtp</c>). Salasana on salaisuus (<c>dotnet user-secrets</c>).
/// </summary>
public sealed class SmtpSettings
{
    /// <summary>Lähettäjän osoite.</summary>
    public string From { get; init; } = string.Empty;

    /// <summary>SMTP-palvelin.</summary>
    public string Host { get; init; } = string.Empty;

    /// <summary>SMTP-portti.</summary>
    public int Port { get; init; }

    /// <summary>Käytetäänkö TLS:ää.</summary>
    public bool EnableSsl { get; init; }

    /// <summary>Käyttäjätunnus tai tyhjä.</summary>
    public string UserName { get; init; } = string.Empty;

    /// <summary>Salasana (salaisuus).</summary>
    public string Password { get; init; } = string.Empty;

    /// <summary>Kehityksessä: kansio, johon viestit kirjoitetaan <c>.eml</c>-tiedostoina palvelimen sijaan. Tyhjä = SMTP.</summary>
    public string PickupDirectory { get; init; } = string.Empty;
}
