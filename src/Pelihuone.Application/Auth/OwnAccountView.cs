using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Oma tili (rajapinta.md, <c>GET /oma</c>). Ei sisällä sähköpostia (kielto 8).
/// </summary>
/// <param name="UserId">Tunniste.</param>
/// <param name="DisplayName">Näyttönimi tai <c>null</c>.</param>
/// <param name="Role">Rooli.</param>
/// <param name="AcceptedGuidelinesVersion">Hyväksytty sääntöversio tai <c>null</c>.</param>
/// <param name="CurrentGuidelinesVersion">Voimassa oleva sääntöversio tai <c>null</c>, jos sääntöjä ei ole julkaistu.</param>
/// <param name="Language">Ilmoitusten kieli (sääntö 31).</param>
/// <param name="WantsEventNotifications">Tapahtumailmoitukset päällä (sääntö 27).</param>
public sealed record OwnAccountView(
    Guid UserId,
    string? DisplayName,
    Role Role,
    int? AcceptedGuidelinesVersion,
    int? CurrentGuidelinesVersion,
    Language Language,
    bool WantsEventNotifications)
{
    /// <summary>
    /// Muodostaa näkymän.
    /// </summary>
    /// <param name="user">Käyttäjä.</param>
    /// <param name="guidelines">Voimassa olevat säännöt tai <c>null</c>.</param>
    /// <returns>Näkymä.</returns>
    public static OwnAccountView From(User user, RoomGuidelines? guidelines) =>
        new(user.Id, user.DisplayName, user.Role, user.AcceptedGuidelinesVersion, guidelines?.Version, user.Language, user.WantsEventNotifications);
}
