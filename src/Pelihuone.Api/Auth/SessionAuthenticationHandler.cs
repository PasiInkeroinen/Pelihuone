using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Pelihuone.Api.Contracts;
using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace Pelihuone.Api.Auth;

/// <summary>
/// Tunnistaa pyynnön istunnon otsakkeesta <c>Authorization: Bearer &lt;istuntotunniste&gt;</c> (ADR 0003).
/// Ilman otsaketta pyyntö on vierailijan. Itse tunnistus on use casessa <see cref="AuthenticateSession"/> (kielto 4).
/// </summary>
internal sealed class SessionAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    /// <summary>Tunnistustavan nimi.</summary>
    internal const string SchemeName = "Istunto";

    private const string BearerPrefix = "Bearer ";
    private const string FailureKey = "pelihuone-istunto-virhe";

    /// <summary>
    /// Luo käsittelijän.
    /// </summary>
    /// <param name="options">Asetukset.</param>
    /// <param name="logger">Lokitus.</param>
    /// <param name="encoder">URL-koodaus.</param>
    public SessionAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    /// <inheritdoc />
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? header = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(header) || !header.StartsWith(BearerPrefix, StringComparison.Ordinal))
        {
            return AuthenticateResult.NoResult();
        }

        AuthenticateSession authenticate = Context.RequestServices.GetRequiredService<AuthenticateSession>();
        Result<AuthenticatedUser> user = await authenticate.Execute(new AuthenticateSessionCommand(header[BearerPrefix.Length..].Trim()), Context.RequestAborted);
        if (user.IsFailure)
        {
            Context.Items[FailureKey] = user.Violation;
            return AuthenticateResult.Fail(user.Violation.Message);
        }

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, user.Value.UserId.ToString()),
            new(ClaimTypes.Role, user.Value.Role.ToString()),
        ];
        ClaimsPrincipal principal = new(new ClaimsIdentity(claims, SchemeName));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }

    /// <inheritdoc />
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        // Vanhentunut istunto kerrotaan erikseen, jotta käyttäjä tietää kirjautua uudelleen (spec 001 kriteeri 43).
        RuleViolation violation = Context.Items[FailureKey] as RuleViolation
            ?? new RuleViolation(RuleCodes.AuthenticationRequired, "Kirjaudu sisään.");
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        await Response.WriteAsJsonAsync(ErrorResponse.From(violation));
    }
}
