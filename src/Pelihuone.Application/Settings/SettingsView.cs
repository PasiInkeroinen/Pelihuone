using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Settings;

/// <summary>
/// Pelihuoneen aukioloajat, poikkeuspäivät ja varausasetukset (spec 008 kriteeri 1).
/// </summary>
/// <param name="OpeningHours">Aukioloajat viikonpäivittäin.</param>
/// <param name="Exceptions">Poikkeuspäivät päivän mukaan.</param>
/// <param name="Policy">Varausasetukset.</param>
public sealed record SettingsView(OpeningHours OpeningHours, IReadOnlyList<OpeningException> Exceptions, BookingPolicy Policy)
{
    /// <summary>
    /// Muodostaa näkymän pelihuoneesta.
    /// </summary>
    /// <param name="room">Pelihuone.</param>
    /// <returns>Näkymä.</returns>
    public static SettingsView From(GameRoom room) => new(room.OpeningHours, room.OpeningExceptions.ToList(), room.Policy);
}
