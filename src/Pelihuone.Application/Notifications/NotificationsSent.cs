namespace Pelihuone.Application.Notifications;

/// <summary>
/// Lähetyksen tulos vastaanottajina.
/// </summary>
/// <param name="Sent">Lähetetyt.</param>
/// <param name="Failed">Epäonnistuneet tällä yrityksellä.</param>
public sealed record NotificationsSent(int Sent, int Failed);
