using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Oma tili (rajapinta.md, Kirjautuminen ja oma tili; spec 005). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/oma")]
[Authorize]
public sealed class AccountController : ControllerBase
{
    /// <summary>
    /// Lukee oman tilin.
    /// </summary>
    /// <param name="useCase">Lue oma tili.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja oma tili.</returns>
    [ProducesResponseType<OwnAccountResponse>(StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] GetOwnAccount useCase, CancellationToken cancellationToken)
    {
        Result<OwnAccountView> account = await useCase.Execute(new GetOwnAccountQuery(), cancellationToken);
        return RuleViolationMapper.Respond(account, value => Ok(OwnAccountResponse.From(value)));
    }

    /// <summary>
    /// Asettaa näyttönimen.
    /// </summary>
    /// <param name="request">Näyttönimi.</param>
    /// <param name="useCase">Aseta näyttönimi.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja oma tili tai sääntövirhe.</returns>
    [ProducesResponseType<OwnAccountResponse>(StatusCodes.Status200OK)]
    [HttpPut("nayttonimi")]
    public async Task<IActionResult> SetDisplayName([FromBody] SetDisplayNameRequest request, [FromServices] SetDisplayName useCase, CancellationToken cancellationToken)
    {
        if (request.DisplayName is null)
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu näyttönimi.");
        }

        Result<OwnAccountView> account = await useCase.Execute(new SetDisplayNameCommand(request.DisplayName), cancellationToken);
        return RuleViolationMapper.Respond(account, value => Ok(OwnAccountResponse.From(value)));
    }

    /// <summary>
    /// Vaihtaa ilmoitusten kielen (spec 011).
    /// </summary>
    /// <param name="request">Kieli.</param>
    /// <param name="useCase">Vaihda kieli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja oma tili tai sääntövirhe.</returns>
    [ProducesResponseType<OwnAccountResponse>(StatusCodes.Status200OK)]
    [HttpPut("kieli")]
    public async Task<IActionResult> SetLanguage([FromBody] SetLanguageRequest request, [FromServices] SetLanguage useCase, CancellationToken cancellationToken)
    {
        if (!Wire.TryParseLanguage(request.Language, out Domain.Users.Language language))
        {
            return RuleViolationMapper.Invalid("Kieli on fi tai en.");
        }

        Result<OwnAccountView> account = await useCase.Execute(new SetLanguageCommand(language), cancellationToken);
        return RuleViolationMapper.Respond(account, value => Ok(OwnAccountResponse.From(value)));
    }

    /// <summary>
    /// Kytkee tapahtumailmoitukset päälle tai pois (spec 011).
    /// </summary>
    /// <param name="request">Valinta.</param>
    /// <param name="useCase">Aseta ilmoitusvalinta.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja oma tili tai sääntövirhe.</returns>
    [ProducesResponseType<OwnAccountResponse>(StatusCodes.Status200OK)]
    [HttpPut("ilmoitukset")]
    public async Task<IActionResult> SetNotificationPreference([FromBody] SetNotificationPreferenceRequest request, [FromServices] SetNotificationPreference useCase, CancellationToken cancellationToken)
    {
        if (request.EventNotifications is null)
        {
            return RuleViolationMapper.Invalid("Anna tapahtumat: true tai false.");
        }

        Result<OwnAccountView> account = await useCase.Execute(new SetNotificationPreferenceCommand(request.EventNotifications.Value), cancellationToken);
        return RuleViolationMapper.Respond(account, value => Ok(OwnAccountResponse.From(value)));
    }

    /// <summary>
    /// Hyväksyy huoneen sääntöjen voimassa olevan version.
    /// </summary>
    /// <param name="useCase">Hyväksy säännöt.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja oma tili tai sääntövirhe.</returns>
    [ProducesResponseType<OwnAccountResponse>(StatusCodes.Status200OK)]
    [HttpPost("saannot-hyvaksytty")]
    public async Task<IActionResult> AcceptGuidelines([FromServices] AcceptGuidelines useCase, CancellationToken cancellationToken)
    {
        Result<OwnAccountView> account = await useCase.Execute(new AcceptGuidelinesCommand(), cancellationToken);
        return RuleViolationMapper.Respond(account, value => Ok(OwnAccountResponse.From(value)));
    }
}
