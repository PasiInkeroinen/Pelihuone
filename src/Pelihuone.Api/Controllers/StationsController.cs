using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Rooms;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Pelipisteet (rajapinta.md, Pelipisteet; spec 007). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/pelipisteet")]
public sealed class StationsController : ControllerBase
{
    /// <summary>
    /// Listaa pelipisteet.
    /// </summary>
    /// <param name="useCase">Listaa pisteet.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja pisteet.</returns>
    [ProducesResponseType<List<StationResponse>>(StatusCodes.Status200OK)]
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List([FromServices] ListStations useCase, CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<StationView>> stations = await useCase.Execute(new ListStationsQuery(), cancellationToken);
        return RuleViolationMapper.Respond(stations, list => Ok(list.Select(StationResponse.From).ToList()));
    }

    /// <summary>
    /// Lisää pelipisteen.
    /// </summary>
    /// <param name="request">Tunnus ja alusta.</param>
    /// <param name="useCase">Lisää piste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja piste tai sääntövirhe.</returns>
    [ProducesResponseType<StationResponse>(StatusCodes.Status201Created)]
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Add([FromBody] AddStationRequest request, [FromServices] AddStation useCase, CancellationToken cancellationToken)
    {
        if (request.Code is null || !Wire.TryParsePlatform(request.Platform, out Platform platform))
        {
            return RuleViolationMapper.Invalid("Anna tunnus ja alusta (pc, ps5 tai switch).");
        }

        Result<StationView> station = await useCase.Execute(new AddStationCommand(request.Code, platform), cancellationToken);
        return RuleViolationMapper.Respond(station, view => Created($"/api/v1/pelipisteet/{view.Code}", StationResponse.From(view)));
    }

    /// <summary>
    /// Asettaa pisteen tilan.
    /// </summary>
    /// <param name="code">Tunnus.</param>
    /// <param name="request">Tila.</param>
    /// <param name="useCase">Aseta tila.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja piste tai sääntövirhe.</returns>
    [ProducesResponseType<StationResponse>(StatusCodes.Status200OK)]
    [HttpPatch("{code}/tila")]
    [Authorize]
    public async Task<IActionResult> SetStatus(string code, [FromBody] SetStationStatusRequest request, [FromServices] SetStationStatus useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseStationStatus(request.Status, out StationStatus status))
        {
            return RuleViolationMapper.Invalid("Tila on kaytossa tai huollossa.");
        }

        Result<StationView> station = await useCase.Execute(new SetStationStatusCommand(code, status), cancellationToken);
        return RuleViolationMapper.Respond(station, view => Ok(StationResponse.From(view)));
    }

    /// <summary>
    /// Siirtää pisteen huoneessa.
    /// </summary>
    /// <param name="code">Tunnus.</param>
    /// <param name="request">Sijainti.</param>
    /// <param name="useCase">Siirrä piste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja piste tai sääntövirhe.</returns>
    [ProducesResponseType<StationResponse>(StatusCodes.Status200OK)]
    [HttpPatch("{code}/sijainti")]
    [Authorize]
    public async Task<IActionResult> Move(string code, [FromBody] PositionDto request, [FromServices] MoveStation useCase, CancellationToken cancellationToken)
    {
        if (request.X is null || request.Y is null)
        {
            return RuleViolationMapper.Invalid("Anna sijainti x ja y.");
        }

        Result<StationView> station = await useCase.Execute(new MoveStationCommand(code, request.X.Value, request.Y.Value), cancellationToken);
        return RuleViolationMapper.Respond(station, view => Ok(StationResponse.From(view)));
    }

    /// <summary>
    /// Poistaa pisteen pysyvästi.
    /// </summary>
    /// <param name="code">Tunnus.</param>
    /// <param name="useCase">Poista piste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("{code}")]
    [Authorize]
    public async Task<IActionResult> Remove(string code, [FromServices] RemoveStation useCase, CancellationToken cancellationToken)
    {
        Result<StationView> station = await useCase.Execute(new RemoveStationCommand(code), cancellationToken);
        return RuleViolationMapper.Respond(station, _ => NoContent());
    }
}
