using Pelihuone.Application.Auth;
using Pelihuone.Application.Notifications;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Lähetä jono -use casen testit: säännöt 27, 28 ja 31 (spec 011, ADR 0007).
/// </summary>
public sealed class SendPendingNotificationsTests
{
    private readonly TestWorld _world = new();

    /// <summary>Tapahtuma tuottaa perutulle varaajalle perumisilmoituksen ja muille tapahtumailmoituksen; järjestäjä ei saa mitään.</summary>
    [Fact]
    public async Task Laheta_TapahtumaJarjestetty_OikeatVastaanottajat()
    {
        // spec 011 kriteeri 1
        await _world.As(_world.User123).Book("PC-4", Time.Tuesday(10), Time.Tuesday(11));
        await _world.As(_world.Admin900).Organize(Time.Tuesday(9), Time.Tuesday(16));

        Result<NotificationsSent> sent = await Send(_world.Admin900);

        Assert.Equal(2, sent.Value.Sent);
        (IReadOnlyList<Email> bcc, string subject, string body) cancelled = Assert.Single(_world.Mail.Messages, m => m.Subject.Contains("peruttiin", StringComparison.Ordinal));
        Assert.Equal("opiskelija123@example.test", Assert.Single(cancelled.bcc).Value);
        Assert.Contains("PC-4", cancelled.body, StringComparison.Ordinal);
        Assert.Contains("10.00–11.00", cancelled.body, StringComparison.Ordinal);
        (IReadOnlyList<Email> bcc, string subject, string body) organized = Assert.Single(_world.Mail.Messages, m => m.Subject.Contains("uusi tapahtuma", StringComparison.Ordinal));
        Assert.Equal("opiskelija456@example.test", Assert.Single(organized.bcc).Value);
    }

    /// <summary>Sama sisältö lähtee piilokopioina ryhmän kokoisina viesteinä.</summary>
    [Fact]
    public async Task Laheta_ViisiVastaanottajaaRyhma2_KolmeViestia()
    {
        // spec 011 kriteeri 10
        // 123, 456 ja kolme lisäkäyttäjää; järjestäjä 900 ei saa ilmoitusta.
        AddStudents(3);
        _world.Settings.NotificationBatchSize = 2;
        await _world.As(_world.Admin900).Organize(Time.Tuesday(9), Time.Tuesday(16));

        await Send(_world.Admin900);

        Assert.Equal([2, 2, 1], _world.Mail.Messages.Select(m => m.Bcc.Count));
    }

    /// <summary>Lähetysraja jättää loput jonoon odottamaan.</summary>
    [Fact]
    public async Task Laheta_Lahetysraja3_LoputOdottavat()
    {
        // spec 011 kriteeri 11
        AddStudents(3);
        _world.Settings.NotificationSendLimit = 3;
        await _world.As(_world.Admin900).Organize(Time.Tuesday(9), Time.Tuesday(16));

        Result<NotificationsSent> sent = await Send(_world.Admin900);

        Assert.Equal(3, sent.Value.Sent);
        Assert.Equal(2, _world.Database.Notifications.Count(n => n.Status == NotificationStatus.Pending));
    }

    /// <summary>SMTP:n virhe jättää ilmoituksen jonoon; yritysrajan jälkeen se on epäonnistunut, ja vain admin lähettää sen uudelleen.</summary>
    [Fact]
    public async Task Laheta_SmtpEiVastaa_JonoonJaYritysrajanJalkeenAdminille()
    {
        // spec 011 kriteerit 7 ja 9
        await _world.As(_world.Admin900).Organize(Time.Tuesday(9), Time.Tuesday(16));
        _world.Mail.Failing = true;

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            await Send(_world.Admin900);
        }

        Assert.All(_world.Database.Notifications, n => Assert.Equal((NotificationStatus.Failed, 3), (n.Status, n.Attempts)));

        _world.Mail.Failing = false;
        Assert.Equal(0, (await Send(_world.Admin900)).Value.Sent);
        Assert.Equal(RuleCodes.Forbidden, (await Send(_world.User123, includeFailed: true)).Violation.Code);
        Assert.Equal(2, (await Send(_world.Admin900, includeFailed: true)).Value.Sent);
        Assert.All(_world.Database.Notifications, n => Assert.Equal(NotificationStatus.Sent, n.Status));
    }

    /// <summary>Ilmoitus kirjoitetaan vastaanottajan kielellä; tapahtumailmoitukset voi kytkeä pois.</summary>
    [Fact]
    public async Task Laheta_KieliJaValinta_NoudatetaanVastaanottajanAsetuksia()
    {
        // spec 011 kriteerit 13 ja 14
        await _world.As(_world.User456).SetLanguage.Execute(new SetLanguageCommand(Language.English), CancellationToken.None);
        await _world.As(_world.User123).SetNotificationPreference.Execute(new SetNotificationPreferenceCommand(false), CancellationToken.None);
        await _world.As(_world.Admin900).Organize(Time.Tuesday(9), Time.Tuesday(16));

        await Send(_world.Admin900);

        (IReadOnlyList<Email> bcc, string subject, string body) message = Assert.Single(_world.Mail.Messages);
        Assert.Equal("opiskelija456@example.test", Assert.Single(message.bcc).Value);
        Assert.StartsWith("Game room: new event", message.subject, StringComparison.Ordinal);
        Assert.Contains("Tue 12 Jan 2027 09:00–16:00", message.body, StringComparison.Ordinal);
    }

    /// <summary>Jonon listaus näyttää vastaanottajan näyttönimen, ja vain admin näkee sen.</summary>
    [Fact]
    public async Task Listaa_Jono_NayttonimiJaVainAdmin()
    {
        // spec 011 kriteeri 12
        await _world.As(_world.Admin900).Organize(Time.Tuesday(9), Time.Tuesday(16));

        Result<Shared.Page<NotificationView>> page = await _world.As(_world.Admin900).ListNotifications.Execute(new ListNotificationsQuery(NotificationStatus.Pending, 1, 20), CancellationToken.None);
        Result<Shared.Page<NotificationView>> denied = await _world.As(_world.User123).ListNotifications.Execute(new ListNotificationsQuery(null, 1, 20), CancellationToken.None);

        Assert.Equal(["Pelaaja 123", "Pelaaja 456"], page.Value.Items.Select(n => n.RecipientDisplayName).Order(StringComparer.Ordinal));
        Assert.Equal(RuleCodes.Forbidden, denied.Violation.Code);
    }

    private void AddStudents(int count)
    {
        for (int i = 1; i <= count; i++)
        {
            _world.AddUser($"lisa{i}@example.test", Role.Student, $"Lisä {i}", acceptGuidelines: true);
        }
    }

    private Task<Result<NotificationsSent>> Send(Guid userId, bool includeFailed = false) =>
        _world.As(userId).SendPendingNotifications.Execute(new SendPendingNotificationsCommand(includeFailed), CancellationToken.None);
}
