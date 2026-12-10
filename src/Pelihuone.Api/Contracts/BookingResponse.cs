using Pelihuone.Application.Bookings;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Varaus-vastaus (rajapinta.md, Kentät).
/// </summary>
/// <param name="Id">Varauksen tunniste.</param>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="Mode">Käyttötapa (vain Switch).</param>
/// <param name="State">Tila hetkellä nyt.</param>
/// <param name="Booker">Varaaja.</param>
/// <param name="CancellationReason">Perumisen syy perutulle.</param>
/// <param name="EndedEarlyAt">Etuajassa lopettamisen hetki UTC:nä tai puuttuu (spec 003).</param>
/// <param name="Actions">Toiminnot, jotka pyytäjä voi tehdä nyt: <c>peru</c>, <c>siirra</c>, <c>pidenna</c>, <c>lopeta</c> (ADR 0010).</param>
public sealed record BookingResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("pelipiste")] string StationCode,
    [property: JsonPropertyName("alku")] string Start,
    [property: JsonPropertyName("loppu")] string End,
    [property: JsonPropertyName("kayttotapa")] string? Mode,
    [property: JsonPropertyName("tila")] string State,
    [property: JsonPropertyName("varaaja")] BookerResponse Booker,
    [property: JsonPropertyName("perumisenSyy")] string? CancellationReason,
    [property: JsonPropertyName("lopetettu")] string? EndedEarlyAt,
    [property: JsonPropertyName("toiminnot")] IReadOnlyList<string> Actions)
{
    /// <summary>
    /// Muodostaa vastauksen varauksesta.
    /// </summary>
    /// <param name="view">Varaus.</param>
    /// <returns>Vastaus.</returns>
    public static BookingResponse From(BookingView view) => new(
        view.Id,
        view.StationCode,
        Wire.Instant(view.Start),
        Wire.Instant(view.End),
        Wire.Mode(view.Mode),
        Wire.State(view.State),
        new BookerResponse(view.UserId, view.DisplayName),
        Wire.Reason(view.CancellationReason),
        view.EndedEarlyAt is null ? null : Wire.Instant(view.EndedEarlyAt.Value),
        view.Actions.Select(Wire.Action).ToList());
}
