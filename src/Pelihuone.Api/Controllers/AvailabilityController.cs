using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Availability;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Saatavuus ja käytetty aika (rajapinta.md, Saatavuus). Lasketaan joka kysymyksellä (kielto 6).
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1")]
public sealed class AvailabilityController : ControllerBase
{
    /// <summary>
    /// Mikä on vapaana juuri nyt. Kuka tahansa; nimet vain kirjautuneelle.
    /// </summary>
    /// <param name="useCase">Saatavuus nyt.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja pelipisteet.</returns>
    [ProducesResponseType<List<StationNowResponse>>(StatusCodes.Status200OK)]
    [HttpGet("saatavuus/nyt")]
    [AllowAnonymous]
    public async Task<IActionResult> Now([FromServices] GetAvailabilityNow useCase, CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<StationNow>> stations = await useCase.Execute(new GetAvailabilityNowQuery(), cancellationToken);
        return RuleViolationMapper.Respond(stations, list => Ok(list.Select(StationNowResponse.From).ToList()));
    }

    /// <summary>
    /// Päivän varatut välit ja tapahtumat. Kuka tahansa; nimet vain kirjautuneelle.
    /// </summary>
    /// <param name="paiva">Päivä muodossa 2027-01-11.</param>
    /// <param name="useCase">Saatavuus päivälle.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja päivän saatavuus tai 400.</returns>
    [ProducesResponseType<DayAvailabilityResponse>(StatusCodes.Status200OK)]
    [HttpGet("saatavuus")]
    [AllowAnonymous]
    public async Task<IActionResult> ForDay([FromQuery] string? paiva, [FromServices] GetAvailabilityForDay useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseDay(paiva, out DateOnly day))
        {
            return RuleViolationMapper.Invalid("Anna päivä muodossa 2027-01-11.");
        }

        Result<DayAvailability> availability = await useCase.Execute(new GetAvailabilityForDayQuery(day), cancellationToken);
        return RuleViolationMapper.Respond(availability, value => Ok(DayAvailabilityResponse.From(value)));
    }

    /// <summary>
    /// Oma käytetty aika ja jäljellä oleva päiväkiintiö.
    /// </summary>
    /// <param name="paiva">Päivä muodossa 2027-01-11.</param>
    /// <param name="useCase">Käytetty aika.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja käytetty aika tai sääntövirhe.</returns>
    [ProducesResponseType<UsedTimeResponse>(StatusCodes.Status200OK)]
    [HttpGet("kaytetty-aika")]
    [Authorize]
    public async Task<IActionResult> UsedTime([FromQuery] string? paiva, [FromServices] GetUsedTime useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseDay(paiva, out DateOnly day))
        {
            return RuleViolationMapper.Invalid("Anna päivä muodossa 2027-01-11.");
        }

        Result<UsedTimeView> used = await useCase.Execute(new GetUsedTimeQuery(day), cancellationToken);
        return RuleViolationMapper.Respond(used, value => Ok(UsedTimeResponse.From(value)));
    }
}
