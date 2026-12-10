using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Sähköpostin lähetys: kirjautumiskoodi suoraan ja ilmoitukset jonosta (kielto 12, ADR 0007).
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Lähettää kirjautumiskoodin. Toteutus ei saa kirjoittaa koodia eikä osoitetta lokiin (kielto 8).
    /// </summary>
    /// <param name="to">Vastaanottaja.</param>
    /// <param name="code">Selväkielinen koodi; vain viestiin, ei muualle.</param>
    /// <param name="validity">Kuinka kauan koodi on voimassa.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä, joka valmistuu, kun viesti on lähetetty.</returns>
    Task SendLoginCodeAsync(Email to, string code, TimeSpan validity, CancellationToken cancellationToken);

    /// <summary>
    /// Lähettää saman viestin vastaanottajille piilokopioina, jotta he eivät näe toistensa osoitteita (sääntö 28).
    /// Epäonnistuminen heittää poikkeuksen; jono kirjaa sen.
    /// </summary>
    /// <param name="bcc">Vastaanottajat piilokopioina.</param>
    /// <param name="subject">Aihe.</param>
    /// <param name="body">Teksti.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä, joka valmistuu, kun viesti on lähetetty.</returns>
    Task SendAsync(IReadOnlyList<Email> bcc, string subject, string body, CancellationToken cancellationToken);
}
