using Microsoft.AspNetCore.Diagnostics;
using Pelihuone.Api.Contracts;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Errors;

/// <summary>
/// Muuntaa tietokannan varmistuksen hylkäyksen (ADR 0002) samaksi vastaukseksi kuin sääntö 14: 409 <c>paallekkainen-varaus</c>.
/// </summary>
internal sealed class ConflictExceptionHandler : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ConflictException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await httpContext.Response.WriteAsJsonAsync(
            ErrorResponse.From(new RuleViolation(RuleCodes.OverlappingBooking, "Pelipiste on jo varattu tälle ajalle.")),
            cancellationToken);
        return true;
    }
}
