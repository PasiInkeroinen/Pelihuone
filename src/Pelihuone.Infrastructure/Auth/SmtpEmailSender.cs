using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;
using System.Globalization;
using System.Net;
using System.Net.Mail;

namespace Pelihuone.Infrastructure.Auth;

/// <summary>
/// Lähettää kirjautumiskoodin SMTP:llä. Kehityksessä viestit kirjoitetaan kansioon (<see cref="SmtpSettings.PickupDirectory"/>),
/// ei lokiin (kielto 8). Ei kirjoita koodia eikä osoitetta lokiin missään tilanteessa.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpSettings _settings;

    /// <summary>
    /// Luo lähettäjän.
    /// </summary>
    /// <param name="settings">SMTP-asetukset; salasana on salaisuus (<c>dotnet user-secrets</c>).</param>
    public SmtpEmailSender(SmtpSettings settings)
    {
        _settings = settings;
    }

    /// <inheritdoc />
    public async Task SendLoginCodeAsync(Email to, string code, TimeSpan validity, CancellationToken cancellationToken)
    {
        using MailMessage message = new(_settings.From, to.Value)
        {
            Subject = "Pelihuoneen kirjautumiskoodi",
            Body = string.Create(
                CultureInfo.InvariantCulture,
                $"Kirjautumiskoodisi on {code}.\n\nKoodi on voimassa {(int)validity.TotalMinutes} minuuttia. Jos et pyytänyt koodia, voit jättää viestin huomiotta."),
        };

        using SmtpClient client = CreateClient();
        await client.SendMailAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public async Task SendAsync(IReadOnlyList<Email> bcc, string subject, string body, CancellationToken cancellationToken)
    {
        // Näkyvä vastaanottaja on lähettäjä itse, jotta vastaanottajat eivät näe toistensa osoitteita (ADR 0007).
        using MailMessage message = new(_settings.From, _settings.From) { Subject = subject, Body = body };
        foreach (Email recipient in bcc)
        {
            message.Bcc.Add(recipient.Value);
        }

        using SmtpClient client = CreateClient();
        await client.SendMailAsync(message, cancellationToken);
    }

    private SmtpClient CreateClient()
    {
        if (!string.IsNullOrWhiteSpace(_settings.PickupDirectory))
        {
            Directory.CreateDirectory(_settings.PickupDirectory);
            return new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = Path.GetFullPath(_settings.PickupDirectory),
            };
        }

        SmtpClient client = new(_settings.Host, _settings.Port) { EnableSsl = _settings.EnableSsl };
        if (!string.IsNullOrEmpty(_settings.UserName))
        {
            client.Credentials = new NetworkCredential(_settings.UserName, _settings.Password);
        }

        return client;
    }
}
