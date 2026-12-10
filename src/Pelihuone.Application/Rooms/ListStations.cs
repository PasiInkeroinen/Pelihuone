using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Listaa pelipisteet (spec 007 kriteeri 1). Kuka tahansa; poistetut eivät näy.
/// </summary>
public sealed class ListStations
{
    private readonly IRoomRepository _rooms;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelipisteet.</param>
    public ListStations(IRoomRepository rooms)
    {
        _rooms = rooms;
    }

    /// <summary>
    /// Listaa pisteet tunnuksen mukaan.
    /// </summary>
    /// <param name="query">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Pisteet.</returns>
    public async Task<Result<IReadOnlyList<StationView>>> Execute(ListStationsQuery query, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<StationView>>.Ok((await _rooms.ListStationsAsync(cancellationToken)).Select(StationView.From).ToList());
}
