using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Ilmoituksen testit: sääntö 28 (yritysraja ja tila jonossa).
/// </summary>
public sealed class NotificationTests
{
    /// <summary>Uusi ilmoitus odottaa jonossa ilman yrityksiä.</summary>
    [Fact]
    public void Luo_AiheJaTeksti_Odottaa()
    {
        Notification notification = Create();

        Assert.Equal(NotificationStatus.Pending, notification.Status);
        Assert.Equal(0, notification.Attempts);
        Assert.Equal(Fixture.User123, notification.RecipientId);
    }

    /// <summary>Tyhjä aihe tai teksti hylätään.</summary>
    /// <param name="subject">Aihe.</param>
    /// <param name="body">Teksti.</param>
    [Theory]
    [InlineData("", "Teksti")]
    [InlineData("Aihe", " ")]
    public void Luo_TyhjaAiheTaiTeksti_HylkaaVirheellinenArvo(string subject, string body)
    {
        Result<Notification> notification = Notification.Create(Fixture.User123, NotificationKind.RoomEventOrganized, Language.Finnish, subject, body, Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, notification.Violation.Code);
    }

    /// <summary>Epäonnistunut yritys jättää ilmoituksen odottamaan, kunnes yritysraja täyttyy.</summary>
    [Fact]
    public void MerkitseEpaonnistuneeksi_Yritysraja3_KolmannellaEpaonnistunut()
    {
        // spec 011 kriteeri 9
        Notification notification = Create();

        notification.MarkFailed(Fixture.Now, 3);
        notification.MarkFailed(Fixture.Now, 3);
        Assert.Equal(NotificationStatus.Pending, notification.Status);

        notification.MarkFailed(Fixture.Monday(9), 3);
        Assert.Equal(NotificationStatus.Failed, notification.Status);
        Assert.Equal(3, notification.Attempts);
        Assert.Equal(Fixture.Monday(9), notification.LastAttemptAt);
    }

    /// <summary>Lähetetty ilmoitus kirjaa lähetyshetken.</summary>
    [Fact]
    public void MerkitseLahetetyksi_EpaonnistuneenJalkeen_Lahetetty()
    {
        // spec 011 kriteeri 9
        Notification notification = Create();
        notification.MarkFailed(Fixture.Now, 1);

        notification.MarkSent(Fixture.Monday(9));

        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.Equal(Fixture.Monday(9), notification.SentAt);
        Assert.Equal(2, notification.Attempts);
    }

    private static Notification Create() =>
        Notification.Create(Fixture.User123, NotificationKind.RoomEventOrganized, Language.Finnish, "Pelihuone: uusi tapahtuma", "Turnaus ti 12.1.2027", Fixture.Now).Value;
}
