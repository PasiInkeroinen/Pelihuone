using Pelihuone.Application.Shared;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Notifications;

/// <summary>
/// Lähettää jonon ilmoitukset (spec 011, ADR 0007). Toteuttaa säännön 28: vain tallennetut ilmoitukset lähtevät,
/// saman sisällön vastaanottajat piilokopioina ryhmissä, epäonnistunut jää jonoon yritysrajaan asti.
/// API kutsuu tätä ilmoituksia tuottavan pyynnön lopussa; admin voi kutsua sitä myös epäonnistuneille.
/// </summary>
public sealed class SendPendingNotifications
{
    private readonly INotificationRepository _notifications;
    private readonly IUserRepository _users;
    private readonly IEmailSender _sender;
    private readonly ISystemSettings _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="notifications">Ilmoitusjono.</param>
    /// <param name="users">Käyttäjät (osoitteet lähetyshetkellä).</param>
    /// <param name="sender">Sähköpostin lähetys.</param>
    /// <param name="settings">Yritysraja, ryhmän koko ja lähetysraja.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public SendPendingNotifications(
        INotificationRepository notifications,
        IUserRepository users,
        IEmailSender sender,
        ISystemSettings settings,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser)
    {
        _notifications = notifications;
        _users = users;
        _sender = sender;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lähettää odottavat (ja pyydettäessä epäonnistuneet) ilmoitukset vanhin ensin lähetysrajaan asti.
    /// </summary>
    /// <param name="command">Otetaanko epäonnistuneet mukaan.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Lähetettyjen ja epäonnistuneiden määrä tai sääntövirhe.</returns>
    public async Task<Result<NotificationsSent>> Execute(SendPendingNotificationsCommand command, CancellationToken cancellationToken)
    {
        if (command.IncludeFailed)
        {
            Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
            if (adminId.IsFailure)
            {
                return Result<NotificationsSent>.Fail(adminId.Violation);
            }
        }

        IReadOnlyList<Notification> sendable = await _notifications.FindSendableAsync(command.IncludeFailed, _settings.NotificationSendLimit, cancellationToken);
        if (sendable.Count == 0)
        {
            return Result<NotificationsSent>.Ok(new NotificationsSent(0, 0));
        }

        Dictionary<Guid, User> recipients = (await _users.FindByIdsAsync(sendable.Select(n => n.RecipientId).Distinct().ToArray(), cancellationToken))
            .ToDictionary(u => u.Id);
        DateTimeOffset now = _clock.Now();
        int sent = 0;
        int failed = 0;

        // Sama aihe ja teksti on sama viesti: se lähtee piilokopioina ryhmissä (ADR 0007).
        foreach (IGrouping<(string Subject, string Body), Notification> message in sendable.GroupBy(n => (n.Subject, n.Body)))
        {
            foreach (Notification[] batch in message.Chunk(Math.Max(1, _settings.NotificationBatchSize)))
            {
                List<Notification> deliverable = batch.Where(n => recipients.ContainsKey(n.RecipientId)).ToList();
                foreach (Notification orphan in batch.Where(n => !recipients.ContainsKey(n.RecipientId)))
                {
                    orphan.MarkFailed(now, _settings.NotificationMaxAttempts);
                    failed++;
                }

                if (deliverable.Count == 0)
                {
                    continue;
                }

                bool delivered = await TrySendAsync(deliverable.Select(n => recipients[n.RecipientId].Email).ToList(), message.Key.Subject, message.Key.Body, cancellationToken);
                foreach (Notification notification in deliverable)
                {
                    if (delivered)
                    {
                        notification.MarkSent(now);
                    }
                    else
                    {
                        notification.MarkFailed(now, _settings.NotificationMaxAttempts);
                    }
                }

                sent += delivered ? deliverable.Count : 0;
                failed += delivered ? 0 : deliverable.Count;
            }
        }

        // Tilat tallennetaan lähetyksen jälkeen, jotta SMTP:n odotus ei pidä kirjoitusvuoroa (ADR 0002).
        return await _unitOfWork.RunAsync(() => Task.FromResult(Result<NotificationsSent>.Ok(new NotificationsSent(sent, failed))), cancellationToken);
    }

    private async Task<bool> TrySendAsync(IReadOnlyList<Email> bcc, string subject, string body, CancellationToken cancellationToken)
    {
        try
        {
            await _sender.SendAsync(bcc, subject, body, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // SMTP:n virhe ei kaada pyyntöä: ilmoitus jää jonoon (sääntö 28). Virheen tiedot eivät sisällä osoitteita.
            return false;
        }
    }
}
