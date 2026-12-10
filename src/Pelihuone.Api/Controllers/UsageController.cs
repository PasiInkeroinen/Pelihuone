using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Statistics;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Käyttöaste adminille (rajapinta.md, Käyttöaste; spec 012). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/kayttoaste")]
[Authorize]
public sealed class UsageController : ControllerBase
{
    /// <summary>
    /// Laskee käyttöasteen jaksolle; molemmat päivät kuuluvat jaksoon.
    /// </summary>
    /// <param name="alku">Ensimmäinen päivä, esim. 2027-01-11.</param>
    /// <param name="loppu">Viimeinen päivä.</param>
    /// <param name="useCase">Laske käyttöaste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja käyttöaste tai sääntövirhe.</returns>
    [ProducesResponseType<UsageResponse>(StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? alku, [FromQuery] string? loppu, [FromServices] GetUsage useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseDay(alku, out DateOnly from) || !Wire.TryParseDay(loppu, out DateOnly to))
        {
            return RuleViolationMapper.Invalid("Anna alku ja loppu muodossa 2027-01-11.");
        }

        Result<UsageView> usage = await useCase.Execute(new GetUsageQuery(from, to), cancellationToken);
        return RuleViolationMapper.Respond(usage, view => Ok(UsageResponse.From(view)));
    }
}
