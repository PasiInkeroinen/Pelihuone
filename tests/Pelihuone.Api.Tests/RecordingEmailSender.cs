using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;
using System.Collections.Concurrent;

namespace Pelihuone.Api.Tests;

/// <summary>
/// SMTP:n tilalla API-testeissä: tallentaa kirjautumiskoodit ja ilmoitukset, ja osaa epäonnistua kuin SMTP ei vastaisi (spec 011).
/// </summary>
public sealed class RecordingEmailSender : IEmailSender
{
    /// <summary>Lähetetyt kirjautumiskoodit.</summary>
    public ConcurrentQueue<(string To, string Code)> Sent { get; } = new();

    /// <summary>Lähetetyt ilmoitukset: piilokopiovastaanottajat, aihe ja teksti.</summary>
    public ConcurrentQueue<(IReadOnlyList<string> Bcc, string Subject, string Body)> Messages { get; } = new();

    /// <summary>Kun tosi, ilmoituksen lähetys heittää.</summary>
    public bool Failing { get; set; }

    /// <inheritdoc />
    public Task SendLoginCodeAsync(Email to, string code, TimeSpan validity, CancellationToken cancellationToken)
    {
        Sent.Enqueue((to.Value, code));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SendAsync(IReadOnlyList<Email> bcc, string subject, string body, CancellationToken cancellationToken)
    {
        if (Failing)
        {
            throw new InvalidOperationException("SMTP ei vastaa (testi).");
        }

        Messages.Enqueue((bcc.Select(e => e.Value).ToList(), subject, body));
        return Task.CompletedTask;
    }

    /// <summary>
    /// Palauttaa osoitteeseen viimeksi lähetetyn koodin.
    /// </summary>
    /// <param name="to">Osoite.</param>
    /// <returns>Koodi.</returns>
    public string LastCodeFor(string to) => Sent.Last(m => m.To == to).Code;

    /// <summary>
    /// Tyhjentää lähetetyt ja palauttaa toimivan SMTP:n.
    /// </summary>
    public void Clear()
    {
        Sent.Clear();
        Messages.Clear();
        Failing = false;
    }
}
