using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Api.Notifications;
using Pelihuone.Application.Access;
using Pelihuone.Application.Auth;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Roolit ja estot (rajapinta.md, Asetukset, käyttäjät ja estot; spec 008). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class AccessController : ControllerBase
{
    /// <summary>
    /// Hakee käyttäjiä näyttönimen osalla tai sähköpostiosoitteella (spec 014). Osoite ei näy vastauksessa.
    /// </summary>
    /// <param name="haku">Näyttönimen osa.</param>
    /// <param name="sahkoposti">Sähköpostiosoite.</param>
    /// <param name="sivu">Sivu.</param>
    /// <param name="koko">Sivun koko.</param>
    /// <param name="useCase">Hae käyttäjiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja sivu käyttäjiä tai sääntövirhe.</returns>
    [ProducesResponseType<PageResponse<UserSummaryResponse>>(StatusCodes.Status200OK)]
    [HttpGet("kayttajat")]
    public async Task<IActionResult> FindUsers(
        [FromQuery] string? haku,
        [FromQuery] string? sahkoposti,
        [FromQuery] int? sivu,
        [FromQuery] int? koko,
        [FromServices] FindUsers useCase,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(haku) && string.IsNullOrWhiteSpace(sahkoposti))
        {
            return RuleViolationMapper.Invalid("Anna hakuehto: haku (näyttönimen osa) tai sahkoposti.");
        }

        Result<Page<UserSummaryView>> page = await useCase.Execute(
            new FindUsersQuery(haku, string.IsNullOrWhiteSpace(sahkoposti) ? null : sahkoposti, sivu ?? 1, koko ?? Wire.DefaultPageSize),
            cancellationToken);
        return RuleViolationMapper.Respond(page, value => Ok(new PageResponse<UserSummaryResponse>(
            value.Items.Select(UserSummaryResponse.From).ToList(), value.PageNumber, value.PageSize, value.Total)));
    }

    /// <summary>
    /// Listaa voimassa olevat ja tulevat estot (spec 014).
    /// </summary>
    /// <param name="useCase">Listaa estot.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja estot tai sääntövirhe.</returns>
    [ProducesResponseType<List<ActiveSuspensionResponse>>(StatusCodes.Status200OK)]
    [HttpGet("estot")]
    public async Task<IActionResult> ListSuspensions([FromServices] ListSuspensions useCase, CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<ActiveSuspensionView>> suspensions = await useCase.Execute(new ListSuspensionsQuery(), cancellationToken);
        return RuleViolationMapper.Respond(suspensions, list => Ok(list.Select(ActiveSuspensionResponse.From).ToList()));
    }

    /// <summary>
    /// Antaa käyttäjälle roolin.
    /// </summary>
    /// <param name="id">Käyttäjän tunniste.</param>
    /// <param name="request">Rooli.</param>
    /// <param name="useCase">Anna rooli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja käyttäjä tai sääntövirhe.</returns>
    [ProducesResponseType<OwnAccountResponse>(StatusCodes.Status200OK)]
    [HttpPut("kayttajat/{id:guid}/rooli")]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] AssignRoleRequest request, [FromServices] AssignRole useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseRole(request.Role, out Role role))
        {
            return RuleViolationMapper.Invalid("Rooli on opiskelija tai admin.");
        }

        Result<OwnAccountView> account = await useCase.Execute(new AssignRoleCommand(id, role), cancellationToken);
        return RuleViolationMapper.Respond(account, value => Ok(OwnAccountResponse.From(value)));
    }

    /// <summary>
    /// Estää käyttäjän ja peruu eston ajalle osuvat alkamattomat varaukset.
    /// </summary>
    /// <param name="request">Käyttäjä, aikaväli ja syy.</param>
    /// <param name="useCase">Estä käyttäjä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja esto tai sääntövirhe.</returns>
    [ProducesResponseType<SuspensionResponse>(StatusCodes.Status201Created)]
    [HttpPost("estot")]
    [SendNotifications]
    public async Task<IActionResult> Suspend([FromBody] SuspendRequest request, [FromServices] Suspend useCase, CancellationToken cancellationToken)
    {
        if (request.UserId is null || !Wire.TryParseInstant(request.Start, out DateTimeOffset start) || !Wire.TryParseInstant(request.End, out DateTimeOffset end))
        {
            return RuleViolationMapper.Invalid("Anna käyttäjä sekä alku ja loppu aikavyöhykkeen kanssa.");
        }

        Result<SuspensionView> suspension = await useCase.Execute(new SuspendCommand(request.UserId.Value, start, end, request.Reason), cancellationToken);
        return RuleViolationMapper.Respond(suspension, view => Created($"/api/v1/estot/{view.Id}", SuspensionResponse.From(view)));
    }

    /// <summary>
    /// Poistaa eston.
    /// </summary>
    /// <param name="id">Eston tunniste.</param>
    /// <param name="useCase">Poista esto.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("estot/{id:guid}")]
    public async Task<IActionResult> Lift(Guid id, [FromServices] LiftSuspension useCase, CancellationToken cancellationToken)
    {
        Result<Guid> lifted = await useCase.Execute(new LiftSuspensionCommand(id), cancellationToken);
        return RuleViolationMapper.Respond(lifted, _ => NoContent());
    }
}
