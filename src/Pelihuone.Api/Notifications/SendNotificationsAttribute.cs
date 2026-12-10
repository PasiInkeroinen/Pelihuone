using Microsoft.AspNetCore.Mvc;

namespace Pelihuone.Api.Notifications;

/// <summary>
/// Merkitsee reitin, joka voi tuottaa ilmoituksia (sääntö 27). Sen lopussa lähetetään jono (<see cref="SendNotificationsFilter"/>).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class SendNotificationsAttribute : TypeFilterAttribute
{
    /// <summary>
    /// Luo merkinnän.
    /// </summary>
    public SendNotificationsAttribute()
        : base(typeof(SendNotificationsFilter))
    {
    }
}
