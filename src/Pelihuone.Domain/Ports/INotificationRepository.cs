using Pelihuone.Domain.Notifications;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Ilmoitusjono (ADR 0007). Ilmoitus lisätään samassa yksikössä kuin muutos, josta se kertoo.
/// </summary>
public interface INotificationRepository
{
    /// <summary>
    /// Lisää ilmoituksen jonoon.
    /// </summary>
    /// <param name="notification">Ilmoitus.</param>
    void Add(Notification notification);

    /// <summary>
    /// Hakee lähetettävät ilmoitukset vanhin ensin: odottavat ja halutessa myös epäonnistuneet (sääntö 28).
    /// </summary>
    /// <param name="includeFailed">Otetaanko epäonnistuneet mukaan (adminin uudelleenlähetys).</param>
    /// <param name="take">Enimmäismäärä (lähetysraja).</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Ilmoitukset.</returns>
    Task<IReadOnlyList<Notification>> FindSendableAsync(bool includeFailed, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Hakee ilmoitukset uusin ensin sivu kerrallaan.
    /// </summary>
    /// <param name="status">Tila tai <c>null</c> kaikille.</param>
    /// <param name="skip">Ohitettavien määrä.</param>
    /// <param name="take">Enimmäismäärä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Ilmoitukset ja kokonaismäärä.</returns>
    Task<(IReadOnlyList<Notification> Items, int Total)> ListAsync(NotificationStatus? status, int skip, int take, CancellationToken cancellationToken);
}
