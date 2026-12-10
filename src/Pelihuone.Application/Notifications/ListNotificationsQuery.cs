using Pelihuone.Domain.Notifications;

namespace Pelihuone.Application.Notifications;

/// <summary>
/// Pyyntö listata ilmoitusjono.
/// </summary>
/// <param name="Status">Tila tai <c>null</c> kaikille.</param>
/// <param name="PageNumber">Sivu, alkaa 1:stä.</param>
/// <param name="PageSize">Sivun koko.</param>
public sealed record ListNotificationsQuery(NotificationStatus? Status, int PageNumber, int PageSize);
