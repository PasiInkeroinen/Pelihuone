using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Api.Notifications;
using Pelihuone.Application.Events;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Tapahtumat (rajapinta.md, Tapahtumat; spec 002). Ei sääntöjä: pyyntö komennoksi, tulos vastaukseksi (kielto 1).
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/tapahtumat")]
public sealed class RoomEventsController : ControllerBase
{
    // Sivutuksen oletuskoko (rajapinta.md, Paginaatio).
    private const int DefaultPageSize = 20;

    /// <summary>
    /// Järjestää tapahtuman ja peruu sen ajalle osuvat alkamattomat varaukset.
    /// </summary>
    /// <param name="request">Nimi, kuvaus, alku ja loppu.</param>
    /// <param name="useCase">Järjestä tapahtuma.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja tapahtuma perutuin varauksin tai sääntövirhe.</returns>
    [ProducesResponseType<OrganizeRoomEventResponse>(StatusCodes.Status201Created)]
    [HttpPost]
    [SendNotifications]
    [Authorize]
    public async Task<IActionResult> Organize([FromBody] OrganizeRoomEventRequest request, [FromServices] OrganizeRoomEvent useCase, CancellationToken cancellationToken)
    {
        if (request.Name is null || request.Start is null || request.End is null)
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu nimi, alku tai loppu.");
        }

        if (!Wire.TryParseInstant(request.Start, out DateTimeOffset start) || !Wire.TryParseInstant(request.End, out DateTimeOffset end))
        {
            return RuleViolationMapper.Invalid("Alku ja loppu ovat ISO 8601 -hetkiä aikavyöhykkeen kanssa, esim. 2027-01-12T13:00:00+02:00.");
        }

        Result<OrganizedRoomEvent> organized = await useCase.Execute(new OrganizeRoomEventCommand(request.Name, request.Description, start, end), cancellationToken);
        return RuleViolationMapper.Respond(organized, value => CreatedAtAction(nameof(Get), new { id = value.RoomEvent.Id }, OrganizeRoomEventResponse.From(value)));
    }

    /// <summary>
    /// Listaa tapahtumat, jotka päättyvät annetusta päivästä alkaen.
    /// </summary>
    /// <param name="alkaen">Päivä muodossa 2027-01-11.</param>
    /// <param name="sivu">Sivu, alkaa 1:stä.</param>
    /// <param name="koko">Sivun koko, enintään 100.</param>
    /// <param name="useCase">Listaa tapahtumat.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja sivu tapahtumia tai 400.</returns>
    [ProducesResponseType<PageResponse<RoomEventResponse>>(StatusCodes.Status200OK)]
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List([FromQuery] string? alkaen, [FromQuery] int? sivu, [FromQuery] int? koko, [FromServices] ListRoomEvents useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseDay(alkaen, out DateOnly from))
        {
            return RuleViolationMapper.Invalid("Anna alkaen-päivä muodossa 2027-01-11.");
        }

        Result<Page<RoomEventView>> page = await useCase.Execute(new ListRoomEventsQuery(from, sivu ?? 1, koko ?? DefaultPageSize), cancellationToken);
        return RuleViolationMapper.Respond(page, value => Ok(new PageResponse<RoomEventResponse>(
            value.Items.Select(RoomEventResponse.From).ToList(), value.PageNumber, value.PageSize, value.Total)));
    }

    /// <summary>
    /// Lukee yhden tapahtuman.
    /// </summary>
    /// <param name="id">Tapahtuman tunniste.</param>
    /// <param name="useCase">Lue tapahtuma.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja tapahtuma tai 404.</returns>
    [ProducesResponseType<RoomEventResponse>(StatusCodes.Status200OK)]
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(Guid id, [FromServices] GetRoomEvent useCase, CancellationToken cancellationToken)
    {
        Result<RoomEventView> roomEvent = await useCase.Execute(new GetRoomEventQuery(id), cancellationToken);
        return RuleViolationMapper.Respond(roomEvent, value => Ok(RoomEventResponse.From(value)));
    }

    /// <summary>
    /// Peruu tapahtuman ennen sen alkua.
    /// </summary>
    /// <param name="id">Tapahtuman tunniste.</param>
    /// <param name="useCase">Peru tapahtuma.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("{id:guid}")]
    [SendNotifications]
    [Authorize]
    public async Task<IActionResult> Cancel(Guid id, [FromServices] CancelRoomEvent useCase, CancellationToken cancellationToken)
    {
        Result<Guid> cancelled = await useCase.Execute(new CancelRoomEventCommand(id), cancellationToken);
        return RuleViolationMapper.Respond(cancelled, _ => NoContent());
    }
}
