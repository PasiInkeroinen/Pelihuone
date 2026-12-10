using Pelihuone.Application.Notifications;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Ilmoitus jonossa adminille (spec 011 kriteeri 12). Vastaanottaja näyttönimenä, ei osoitteena (kielto 8).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Kind">Laji.</param>
/// <param name="Status">Tila.</param>
/// <param name="Attempts">Yritykset.</param>
/// <param name="CreatedAt">Luontihetki UTC:nä.</param>
/// <param name="Subject">Aihe.</param>
/// <param name="Recipient">Vastaanottajan näyttönimi.</param>
public sealed record NotificationResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("laji")] string Kind,
    [property: JsonPropertyName("tila")] string Status,
    [property: JsonPropertyName("yritykset")] int Attempts,
    [property: JsonPropertyName("luotu")] string CreatedAt,
    [property: JsonPropertyName("aihe")] string Subject,
    [property: JsonPropertyName("vastaanottaja")] string? Recipient)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Ilmoitus.</param>
    /// <returns>Vastaus.</returns>
    public static NotificationResponse From(NotificationView view) => new(
        view.Id,
        Wire.NotificationKind(view.Kind),
        Wire.NotificationStatus(view.Status),
        view.Attempts,
        Wire.Instant(view.CreatedAt),
        view.Subject,
        view.RecipientDisplayName);
}
