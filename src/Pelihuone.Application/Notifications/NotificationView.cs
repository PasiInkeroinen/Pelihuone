using Pelihuone.Domain.Notifications;

namespace Pelihuone.Application.Notifications;

/// <summary>
/// Ilmoitus jonon listassa adminille. Vastaanottaja näyttönimenä, ei osoitteena (kielto 8).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Kind">Laji.</param>
/// <param name="Status">Tila.</param>
/// <param name="Attempts">Yritykset.</param>
/// <param name="CreatedAt">Luontihetki.</param>
/// <param name="Subject">Aihe.</param>
/// <param name="RecipientDisplayName">Vastaanottajan näyttönimi tai <c>null</c>.</param>
public sealed record NotificationView(
    Guid Id,
    NotificationKind Kind,
    NotificationStatus Status,
    int Attempts,
    DateTimeOffset CreatedAt,
    string Subject,
    string? RecipientDisplayName);
