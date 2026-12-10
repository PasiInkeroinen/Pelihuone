using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Errors;

/// <summary>
/// Muuntaa sääntövirheen statuskoodiksi ja virherungoksi (rajapinta.md, Statuskoodit). Ei sääntöjä: vain syy → koodi.
/// </summary>
internal static class RuleViolationMapper
{

    /// <summary>
    /// Palauttaa syyn statuskoodin.
    /// </summary>
    /// <param name="code">Sääntövirheen tunnus.</param>
    /// <returns>HTTP-statuskoodi.</returns>
    internal static int StatusOf(string code) => code switch
    {
        RuleCodes.AuthenticationRequired or RuleCodes.SessionExpired or RuleCodes.InvalidCode => StatusCodes.Status401Unauthorized,
        RuleCodes.Forbidden or RuleCodes.UserSuspended or RuleCodes.DomainNotAllowed => StatusCodes.Status403Forbidden,
        RuleCodes.NotFound => StatusCodes.Status404NotFound,
        RuleCodes.OverlappingBooking
            or RuleCodes.RoomEventInProgress
            or RuleCodes.DailyQuotaFull
            or RuleCodes.TvTaken
            or RuleCodes.OverlappingRoomEvent
            or RuleCodes.StartedBookingDuringRoomEvent
            or RuleCodes.AlreadyStarted
            or RuleCodes.AlreadyCancelled
            or RuleCodes.NotInProgress
            or RuleCodes.AlreadyEnded
            or RuleCodes.StationCodeTaken
            or RuleCodes.StationHasBookings
            or RuleCodes.TooManyImages => StatusCodes.Status409Conflict,
        RuleCodes.TooManyRequests => StatusCodes.Status429TooManyRequests,
        _ => StatusCodes.Status422UnprocessableEntity,
    };

    /// <summary>
    /// Muodostaa vastauksen sääntövirheestä.
    /// </summary>
    /// <param name="violation">Sääntövirhe.</param>
    /// <returns>Virhevastaus oikealla statuskoodilla.</returns>
    internal static IActionResult ToResult(RuleViolation violation) =>
        new ObjectResult(ErrorResponse.From(violation)) { StatusCode = StatusOf(violation.Code) };

    /// <summary>
    /// Palauttaa onnistuneen tuloksen vastauksen tai sääntövirheen.
    /// </summary>
    /// <typeparam name="T">Tuloksen arvon tyyppi.</typeparam>
    /// <param name="result">Use casen tulos.</param>
    /// <param name="onSuccess">Onnistuneen tuloksen vastaus.</param>
    /// <returns>Vastaus.</returns>
    internal static IActionResult Respond<T>(Result<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value) : ToResult(result.Violation);

    /// <summary>
    /// Muodostaa 400-vastauksen rikkinäisestä pyynnöstä.
    /// </summary>
    /// <param name="message">Mikä pyynnössä on vialla.</param>
    /// <returns>Vastaus.</returns>
    internal static IActionResult Invalid(string message) => new BadRequestObjectResult(ErrorResponse.Invalid(message));
}
