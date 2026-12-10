using Pelihuone.Application.Notifications;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Uudelleenlähetyksen tulos vastaanottajina (spec 011 kriteeri 9).
/// </summary>
/// <param name="Sent">Lähetetyt.</param>
/// <param name="Failed">Epäonnistuneet.</param>
public sealed record NotificationsSentResponse(
    [property: JsonPropertyName("lahetetty")] int Sent,
    [property: JsonPropertyName("epaonnistui")] int Failed)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="sent">Tulos.</param>
    /// <returns>Vastaus.</returns>
    public static NotificationsSentResponse From(NotificationsSent sent) => new(sent.Sent, sent.Failed);
}
