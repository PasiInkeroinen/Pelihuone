using Pelihuone.Application.Access;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Käyttäjä hallinnan haussa (spec 014). Ei sähköpostia (kielto 8).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="DisplayName">Näyttönimi.</param>
/// <param name="Role">Rooli.</param>
/// <param name="SuspendedUntil">Voimassa olevan eston loppu UTC:nä tai puuttuu.</param>
public sealed record UserSummaryResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("nayttonimi")] string? DisplayName,
    [property: JsonPropertyName("rooli")] string Role,
    [property: JsonPropertyName("estettyAsti")] string? SuspendedUntil)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Käyttäjä.</param>
    /// <returns>Vastaus.</returns>
    public static UserSummaryResponse From(UserSummaryView view) => new(
        view.Id,
        view.DisplayName,
        Wire.Role(view.Role),
        view.SuspendedUntil is null ? null : Wire.Instant(view.SuspendedUntil.Value));
}
