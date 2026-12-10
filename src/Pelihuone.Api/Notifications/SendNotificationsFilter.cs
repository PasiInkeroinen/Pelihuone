using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Pelihuone.Application.Notifications;

namespace Pelihuone.Api.Notifications;

/// <summary>
/// Lähettää jonon ilmoitukset saman pyynnön lopussa ennen vastausta (ADR 0007). Ajetaan vain reiteillä, jotka voivat tuottaa
/// ilmoituksia (<see cref="SendNotificationsAttribute"/>), ja vain kun pyyntö onnistui. Ei sääntöjä.
/// </summary>
public sealed class SendNotificationsFilter : IAsyncActionFilter
{
    private readonly SendPendingNotifications _send;

    /// <summary>
    /// Luo suodattimen.
    /// </summary>
    /// <param name="send">Lähetä jono.</param>
    public SendNotificationsFilter(SendPendingNotifications send)
    {
        _send = send;
    }

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ActionExecutedContext executed = await next();
        if (executed.Exception is not null || !Succeeded(executed.Result))
        {
            return;
        }

        // Epäonnistunut lähetys jää jonoon eikä muuta jo tallennetun muutoksen vastausta (sääntö 28).
        await _send.Execute(new SendPendingNotificationsCommand(IncludeFailed: false), context.HttpContext.RequestAborted);
    }

    private static bool Succeeded(IActionResult? result) => result switch
    {
        ObjectResult { StatusCode: int status } => status is >= 200 and < 300,
        ObjectResult => true,
        StatusCodeResult statusCode => statusCode.StatusCode is >= 200 and < 300,
        _ => false,
    };
}
