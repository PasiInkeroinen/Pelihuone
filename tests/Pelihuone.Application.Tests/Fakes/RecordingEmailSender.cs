using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Tallentaa lähetetyt kirjautumiskoodit listaan; mitään ei lähde (spec 005, Lähtötila).
/// </summary>
internal sealed class RecordingEmailSender : IEmailSender
{
    /// <summary>Lähetetyt viestit: vastaanottaja ja koodi.</summary>
    internal List<(Email To, string Code)> Sent { get; } = [];

    /// <inheritdoc />
    public Task SendLoginCodeAsync(Email to, string code, TimeSpan validity, CancellationToken cancellationToken)
    {
        Sent.Add((to, code));
        return Task.CompletedTask;
    }

    /// <summary>Lähetetyt ilmoitukset: piilokopiovastaanottajat, aihe ja teksti.</summary>
    internal List<(IReadOnlyList<Email> Bcc, string Subject, string Body)> Messages { get; } = [];

    /// <summary>Kun tosi, ilmoituksen lähetys heittää kuin SMTP ei vastaisi.</summary>
    internal bool Failing { get; set; }

    /// <inheritdoc />
    public Task SendAsync(IReadOnlyList<Email> bcc, string subject, string body, CancellationToken cancellationToken)
    {
        if (Failing)
        {
            throw new InvalidOperationException("SMTP ei vastaa (testi).");
        }

        Messages.Add((bcc, subject, body));
        return Task.CompletedTask;
    }
}
