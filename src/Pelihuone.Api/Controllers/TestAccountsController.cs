using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Testikäyttäjät kehitysympäristössä (spec 015, ADR 0009). Muualla molemmat reitit vastaavat 404 <c>ei-loydy</c>,
/// koska Program.cs antaa testikäyttäjät vain kehitysympäristössä. Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/kehitys")]
public sealed class TestAccountsController : ControllerBase
{
    /// <summary>
    /// Listaa testikäyttäjät (spec 015 kriteeri 1).
    /// </summary>
    /// <param name="useCase">Listaa testikäyttäjät.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja lista tai 404, kun testikäyttäjät eivät ole käytössä.</returns>
    [ProducesResponseType<List<TestAccountResponse>>(StatusCodes.Status200OK)]
    [HttpGet("testikayttajat")]
    [AllowAnonymous]
    public async Task<IActionResult> List([FromServices] ListTestAccounts useCase, CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<TestAccount>> accounts = await useCase.Execute(new ListTestAccountsQuery(), cancellationToken);
        return RuleViolationMapper.Respond(accounts, list => Ok(list.Select(TestAccountResponse.From).ToList()));
    }

    /// <summary>
    /// Kirjaa testikäyttäjänä sisään ilman koodia (spec 015 kriteerit 2–8).
    /// </summary>
    /// <param name="request">Testikäyttäjän tunnus.</param>
    /// <param name="useCase">Kirjaudu testikäyttäjänä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200, istunto ja käyttäjä kuten koodilla kirjauduttaessa, tai sääntövirhe.</returns>
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [HttpPost("kirjautuminen")]
    [AllowAnonymous]
    public async Task<IActionResult> SignIn([FromBody] TestSignInRequest request, [FromServices] SignInAsTestAccount useCase, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Key))
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu testikäyttäjän tunnus.");
        }

        Result<LoggedIn> loggedIn = await useCase.Execute(new SignInAsTestAccountCommand(request.Key), cancellationToken);
        return RuleViolationMapper.Respond(loggedIn, value => Ok(LoginResponse.From(value)));
    }
}
