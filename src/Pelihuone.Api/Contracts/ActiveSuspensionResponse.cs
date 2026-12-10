using Pelihuone.Application.Access;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Voimassa oleva tai tuleva esto listassa (spec 014 kriteeri 4).
/// </summary>
/// <param name="Id">Eston tunniste.</param>
/// <param name="User">Estetty käyttäjä.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="Reason">Syy.</param>
public sealed record ActiveSuspensionResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("kayttaja")] UserRefResponse User,
    [property: JsonPropertyName("alku")] string Start,
    [property: JsonPropertyName("loppu")] string End,
    [property: JsonPropertyName("syy")] string Reason)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Esto.</param>
    /// <returns>Vastaus.</returns>
    public static ActiveSuspensionResponse From(ActiveSuspensionView view) => new(
        view.Id,
        new UserRefResponse(view.UserId, view.DisplayName),
        Wire.Instant(view.Start),
        Wire.Instant(view.End),
        view.Reason);
}
