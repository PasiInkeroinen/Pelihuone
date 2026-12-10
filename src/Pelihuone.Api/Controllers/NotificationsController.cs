using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Notifications;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Ilmoitusjono adminille (rajapinta.md, Ilmoitukset; spec 011). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/ilmoitukset")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    /// <summary>
    /// Listaa ilmoitusjonon uusin ensin.
    /// </summary>
    /// <param name="tila">Tila: <c>odottaa</c>, <c>lahetetty</c> tai <c>epaonnistunut</c>; puuttuva on kaikki.</param>
    /// <param name="sivu">Sivu.</param>
    /// <param name="koko">Sivun koko.</param>
    /// <param name="useCase">Listaa ilmoitukset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja sivu ilmoituksia tai sääntövirhe.</returns>
    [ProducesResponseType<PageResponse<NotificationResponse>>(StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? tila, [FromQuery] int? sivu, [FromQuery] int? koko, [FromServices] ListNotifications useCase, CancellationToken cancellationToken)
    {
        NotificationStatus? status = null;
        if (tila is not null)
        {
            if (!Wire.TryParseNotificationStatus(tila, out NotificationStatus parsed))
            {
                return RuleViolationMapper.Invalid("Tila on odottaa, lahetetty tai epaonnistunut.");
            }

            status = parsed;
        }

        Result<Page<NotificationView>> page = await useCase.Execute(new ListNotificationsQuery(status, sivu ?? 1, koko ?? Wire.DefaultPageSize), cancellationToken);
        return RuleViolationMapper.Respond(page, value => Ok(new PageResponse<NotificationResponse>(
            value.Items.Select(NotificationResponse.From).ToList(), value.PageNumber, value.PageSize, value.Total)));
    }

    /// <summary>
    /// Lähettää odottavat ja epäonnistuneet ilmoitukset uudelleen (ADR 0007).
    /// </summary>
    /// <param name="useCase">Lähetä jono.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja lähetettyjen määrä tai sääntövirhe.</returns>
    [ProducesResponseType<NotificationsSentResponse>(StatusCodes.Status200OK)]
    [HttpPost("laheta")]
    public async Task<IActionResult> Send([FromServices] SendPendingNotifications useCase, CancellationToken cancellationToken)
    {
        Result<NotificationsSent> sent = await useCase.Execute(new SendPendingNotificationsCommand(IncludeFailed: true), cancellationToken);
        return RuleViolationMapper.Respond(sent, value => Ok(NotificationsSentResponse.From(value)));
    }
}
