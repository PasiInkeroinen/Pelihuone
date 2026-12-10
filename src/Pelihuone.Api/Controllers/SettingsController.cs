using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Settings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Aukioloajat, poikkeuspäivät ja varausasetukset (rajapinta.md, Asetukset; spec 008). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/asetukset")]
[Authorize]
public sealed class SettingsController : ControllerBase
{
    /// <summary>
    /// Lukee asetukset.
    /// </summary>
    /// <param name="useCase">Lue asetukset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja asetukset.</returns>
    [ProducesResponseType<SettingsResponse>(StatusCodes.Status200OK)]
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get([FromServices] GetSettings useCase, CancellationToken cancellationToken) =>
        Respond(await useCase.Execute(new GetSettingsQuery(), cancellationToken));

    /// <summary>
    /// Asettaa viikonpäivien aukioloajat. Puuttuva päivä on suljettu.
    /// </summary>
    /// <param name="request">Viikonpäivä (esim. <c>maanantai</c>) → avaus ja sulkeminen.</param>
    /// <param name="useCase">Aseta aukioloajat.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja asetukset tai sääntövirhe.</returns>
    [ProducesResponseType<SettingsResponse>(StatusCodes.Status200OK)]
    [HttpPut("aukioloajat")]
    public async Task<IActionResult> SetOpeningHours([FromBody] Dictionary<string, OpeningTimeDto> request, [FromServices] SetOpeningHours useCase, CancellationToken cancellationToken)
    {
        Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> days = new();
        foreach (KeyValuePair<string, OpeningTimeDto> day in request)
        {
            if (!Wire.Weekdays.TryGetValue(day.Key, out DayOfWeek weekday)
                || !Wire.TryParseTime(day.Value.Opens, out TimeOnly opens)
                || !Wire.TryParseTime(day.Value.Closes, out TimeOnly closes))
            {
                return RuleViolationMapper.Invalid("Anna viikonpäivät (maanantai…sunnuntai) ja ajat muodossa 07:00.");
            }

            days[weekday] = (opens, closes);
        }

        return Respond(await useCase.Execute(new SetOpeningHoursCommand(days), cancellationToken));
    }

    /// <summary>
    /// Merkitsee poikkeuspäivän. Tyhjä runko tarkoittaa suljettua päivää.
    /// </summary>
    /// <param name="paiva">Päivä muodossa 2027-01-13.</param>
    /// <param name="request">Ajat tai tyhjä.</param>
    /// <param name="useCase">Aseta poikkeuspäivä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja asetukset tai sääntövirhe.</returns>
    [ProducesResponseType<SettingsResponse>(StatusCodes.Status200OK)]
    [HttpPut("poikkeuspaivat/{paiva}")]
    public async Task<IActionResult> SetException(string paiva, [FromBody] OpeningTimeDto request, [FromServices] SetOpeningException useCase, CancellationToken cancellationToken)
    {
        TimeOnly opens = default;
        TimeOnly closes = default;
        bool hasOpens = request.Opens is not null;
        bool hasCloses = request.Closes is not null;
        if (!Wire.TryParseDay(paiva, out DateOnly day)
            || (hasOpens && !Wire.TryParseTime(request.Opens, out opens))
            || (hasCloses && !Wire.TryParseTime(request.Closes, out closes)))
        {
            return RuleViolationMapper.Invalid("Anna päivä muodossa 2027-01-13 ja ajat muodossa 07:00.");
        }

        return Respond(await useCase.Execute(new SetOpeningExceptionCommand(day, hasOpens ? opens : null, hasCloses ? closes : null), cancellationToken));
    }

    /// <summary>
    /// Poistaa poikkeuspäivän.
    /// </summary>
    /// <param name="paiva">Päivä muodossa 2027-01-13.</param>
    /// <param name="useCase">Poista poikkeuspäivä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("poikkeuspaivat/{paiva}")]
    public async Task<IActionResult> RemoveException(string paiva, [FromServices] RemoveOpeningException useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseDay(paiva, out DateOnly day))
        {
            return RuleViolationMapper.Invalid("Anna päivä muodossa 2027-01-13.");
        }

        Result<SettingsView> settings = await useCase.Execute(new RemoveOpeningExceptionCommand(day), cancellationToken);
        return RuleViolationMapper.Respond(settings, _ => NoContent());
    }

    /// <summary>
    /// Asettaa varausasetukset.
    /// </summary>
    /// <param name="request">Minuutit ja päivät.</param>
    /// <param name="useCase">Aseta varausasetukset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja asetukset tai sääntövirhe.</returns>
    [ProducesResponseType<SettingsResponse>(StatusCodes.Status200OK)]
    [HttpPut("varausasetukset")]
    public async Task<IActionResult> SetPolicy([FromBody] BookingPolicyDto request, [FromServices] SetBookingPolicy useCase, CancellationToken cancellationToken)
    {
        if (request.TimeUnit is null || request.MinimumDuration is null || request.MaximumDuration is null
            || request.DailyQuota is null || request.HorizonDays is null)
        {
            return RuleViolationMapper.Invalid("Anna kaikki varausasetukset.");
        }

        return Respond(await useCase.Execute(
            new SetBookingPolicyCommand(
                TimeSpan.FromMinutes(request.TimeUnit.Value),
                TimeSpan.FromMinutes(request.MinimumDuration.Value),
                TimeSpan.FromMinutes(request.MaximumDuration.Value),
                TimeSpan.FromMinutes(request.DailyQuota.Value),
                TimeSpan.FromDays(request.HorizonDays.Value)),
            cancellationToken));
    }

    private IActionResult Respond(Result<SettingsView> settings) =>
        RuleViolationMapper.Respond(settings, view => Ok(SettingsResponse.From(view)));
}
