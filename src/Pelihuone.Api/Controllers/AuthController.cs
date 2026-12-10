using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Kirjautuminen sähköpostikoodilla (rajapinta.md, Kirjautuminen; spec 005; ADR 0003). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1")]
public sealed class AuthController : ControllerBase
{
    private const string BearerPrefix = "Bearer ";

    /// <summary>
    /// Lähettää kirjautumiskoodin sähköpostiin.
    /// </summary>
    /// <param name="request">Osoite.</param>
    /// <param name="useCase">Pyydä koodi.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>202 tai sääntövirhe; 429:ssä otsake <c>Retry-After</c>.</returns>
    [ProducesResponseType<LoginCodeRequestedResponse>(StatusCodes.Status202Accepted)]
    [HttpPost("kirjautuminen/koodi")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestCode([FromBody] RequestLoginCodeRequest request, [FromServices] RequestLoginCode useCase, CancellationToken cancellationToken)
    {
        if (request.Email is null)
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu sähköpostiosoite.");
        }

        Result<LoginCodeRequested> requested = await useCase.Execute(new RequestLoginCodeCommand(request.Email), cancellationToken);
        if (requested.IsFailure && requested.Violation.Code == RuleCodes.TooManyRequests
            && requested.Violation.Details.TryGetValue("sekunnit", out string? seconds))
        {
            Response.Headers.RetryAfter = seconds;
        }

        return RuleViolationMapper.Respond(requested, value => Accepted(new LoginCodeRequestedResponse(
            "Jos osoite on sallittu, siihen lähetettiin kirjautumiskoodi.", (int)value.Validity.TotalMinutes)));
    }

    /// <summary>
    /// Kirjautuu koodilla ja palauttaa istuntotunnisteen.
    /// </summary>
    /// <param name="request">Osoite ja koodi.</param>
    /// <param name="useCase">Kirjaudu koodilla.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja istunto tai sääntövirhe.</returns>
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [HttpPost("kirjautuminen")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, [FromServices] LoginWithCode useCase, CancellationToken cancellationToken)
    {
        if (request.Email is null || request.Code is null)
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu sähköpostiosoite tai koodi.");
        }

        Result<LoggedIn> loggedIn = await useCase.Execute(new LoginWithCodeCommand(request.Email, request.Code), cancellationToken);
        return RuleViolationMapper.Respond(loggedIn, value => Ok(LoginResponse.From(value)));
    }

    /// <summary>
    /// Päättää tämän laitteen istunnon.
    /// </summary>
    /// <param name="useCase">Kirjaudu ulos.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpPost("uloskirjautuminen")]
    [Authorize]
    public async Task<IActionResult> Logout([FromServices] Logout useCase, CancellationToken cancellationToken)
    {
        string header = Request.Headers.Authorization.ToString();
        string token = header.StartsWith(BearerPrefix, StringComparison.Ordinal) ? header[BearerPrefix.Length..].Trim() : string.Empty;

        Result<Guid> ended = await useCase.Execute(new LogoutCommand(token), cancellationToken);
        return RuleViolationMapper.Respond(ended, _ => NoContent());
    }
}
