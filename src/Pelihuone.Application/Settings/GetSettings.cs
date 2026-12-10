using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Settings;

/// <summary>
/// Lue asetukset (spec 008 kriteeri 1). Kuka tahansa: aukioloajat ja varausasetukset ovat julkisia.
/// </summary>
public sealed class GetSettings
{
    private readonly IRoomRepository _rooms;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone.</param>
    public GetSettings(IRoomRepository rooms)
    {
        _rooms = rooms;
    }

    /// <summary>
    /// Lukee asetukset.
    /// </summary>
    /// <param name="query">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Asetukset.</returns>
    public async Task<Result<SettingsView>> Execute(GetSettingsQuery query, CancellationToken cancellationToken) =>
        Result<SettingsView>.Ok(SettingsView.From(await _rooms.GetRoomAsync(cancellationToken)));
}
