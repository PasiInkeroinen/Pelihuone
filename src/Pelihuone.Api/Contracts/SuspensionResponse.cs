using Pelihuone.Application.Access;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Asetettu esto ja sen perumat varaukset (spec 008 kriteeri 17).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="UserId">Estetty käyttäjä.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="Reason">Syy.</param>
/// <param name="CancelledBookings">Perutut varaukset.</param>
public sealed record SuspensionResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("kayttaja")] Guid UserId,
    [property: JsonPropertyName("alku")] string Start,
    [property: JsonPropertyName("loppu")] string End,
    [property: JsonPropertyName("syy")] string Reason,
    [property: JsonPropertyName("perututVaraukset")] IReadOnlyList<CancelledBookingResponse> CancelledBookings)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Esto.</param>
    /// <returns>Vastaus.</returns>
    public static SuspensionResponse From(SuspensionView view) => new(
        view.Id,
        view.UserId,
        Wire.Instant(view.Start),
        Wire.Instant(view.End),
        view.Reason,
        view.CancelledBookings.Select(CancelledBookingResponse.From).ToList());
}
