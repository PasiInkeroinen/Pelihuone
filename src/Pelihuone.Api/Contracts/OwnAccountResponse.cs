using Pelihuone.Application.Auth;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Oma tili (spec 005 kriteeri 22). Ei sähköpostia (kielto 8).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="DisplayName">Näyttönimi.</param>
/// <param name="Role">Rooli.</param>
/// <param name="AcceptedGuidelinesVersion">Hyväksytty sääntöversio.</param>
/// <param name="CurrentGuidelinesVersion">Voimassa oleva sääntöversio.</param>
/// <param name="Language">Ilmoitusten kieli: <c>fi</c> tai <c>en</c> (spec 011).</param>
/// <param name="EventNotifications">Tapahtumailmoitukset päällä (spec 011).</param>
public sealed record OwnAccountResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("nayttonimi")] string? DisplayName,
    [property: JsonPropertyName("rooli")] string Role,
    [property: JsonPropertyName("hyvaksyttySaantoversio")] int? AcceptedGuidelinesVersion,
    [property: JsonPropertyName("voimassaOlevaSaantoversio")] int? CurrentGuidelinesVersion,
    [property: JsonPropertyName("kieli")] string Language,
    [property: JsonPropertyName("tapahtumailmoitukset")] bool EventNotifications)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Oma tili.</param>
    /// <returns>Vastaus.</returns>
    public static OwnAccountResponse From(OwnAccountView view) =>
        new(
            view.UserId,
            view.DisplayName,
            Wire.Role(view.Role),
            view.AcceptedGuidelinesVersion,
            view.CurrentGuidelinesVersion,
            Wire.Language(view.Language),
            view.WantsEventNotifications);
}
