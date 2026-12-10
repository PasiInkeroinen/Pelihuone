using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Notifications;

/// <summary>
/// Ilmoitus jonossa: yksi sähköposti yhdelle käyttäjälle. Tallentaa vastaanottajan tunnisteen, ei osoitetta (kielto 8, ADR 0007).
/// </summary>
public sealed class Notification
{
    private Notification(Guid id, Guid recipientId, NotificationKind kind, Language language, string subject, string body, DateTimeOffset createdAt)
    {
        Id = id;
        RecipientId = recipientId;
        Kind = kind;
        Language = language;
        Subject = subject;
        Body = body;
        CreatedAt = createdAt;
        Status = NotificationStatus.Pending;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private Notification()
    {
        Subject = null!;
        Body = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Vastaanottajan tunniste.</summary>
    public Guid RecipientId { get; private set; }

    /// <summary>Laji.</summary>
    public NotificationKind Kind { get; private set; }

    /// <summary>Kieli, jolla teksti on kirjoitettu.</summary>
    public Language Language { get; private set; }

    /// <summary>Aihe.</summary>
    public string Subject { get; private set; }

    /// <summary>Teksti.</summary>
    public string Body { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Tila.</summary>
    public NotificationStatus Status { get; private set; }

    /// <summary>Lähetysyritysten määrä.</summary>
    public int Attempts { get; private set; }

    /// <summary>Viimeisin yritys tai <c>null</c>.</summary>
    public DateTimeOffset? LastAttemptAt { get; private set; }

    /// <summary>Lähetyshetki tai <c>null</c>.</summary>
    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>
    /// Luo ilmoituksen jonoon.
    /// </summary>
    /// <param name="recipientId">Vastaanottaja.</param>
    /// <param name="kind">Laji.</param>
    /// <param name="language">Tekstin kieli.</param>
    /// <param name="subject">Aihe, 1–200 merkkiä.</param>
    /// <param name="body">Teksti, 1–4000 merkkiä.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Ilmoitus tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<Notification> Create(Guid recipientId, NotificationKind kind, Language language, string subject, string body, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 200 || string.IsNullOrWhiteSpace(body) || body.Length > 4000)
        {
            return Result<Notification>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Ilmoituksen aihe on 1–200 ja teksti 1–4000 merkkiä."));
        }

        return Result<Notification>.Ok(new Notification(Guid.NewGuid(), recipientId, kind, language, subject, body, now));
    }

    /// <summary>
    /// Kirjaa onnistuneen lähetyksen (sääntö 28).
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    public void MarkSent(DateTimeOffset now)
    {
        Attempts++;
        LastAttemptAt = now;
        SentAt = now;
        Status = NotificationStatus.Sent;
    }

    /// <summary>
    /// Kirjaa epäonnistuneen lähetyksen. Toteuttaa säännön 28: yritysrajan täyttyessä ilmoitus on epäonnistunut,
    /// eikä sitä yritetä enää ilman adminia.
    /// </summary>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="maxAttempts">Yritysraja.</param>
    public void MarkFailed(DateTimeOffset now, int maxAttempts)
    {
        Attempts++;
        LastAttemptAt = now;
        Status = Attempts >= maxAttempts ? NotificationStatus.Failed : NotificationStatus.Pending;
    }
}
