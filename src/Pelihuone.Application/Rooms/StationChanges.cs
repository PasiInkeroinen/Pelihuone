using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Yhteinen kulku pelipisteen muutoksille: vain admin (sääntö 20), poistettu tai tuntematon piste ei löydy.
/// </summary>
internal static class StationChanges
{
    /// <summary>
    /// Ajaa muutoksen pisteelle yhdessä yksikössä.
    /// </summary>
    /// <param name="rooms">Pelipisteet.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    /// <param name="code">Tunnus.</param>
    /// <param name="change">Muutos.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Muutettu piste tai sääntövirhe.</returns>
    internal static Task<Result<StationView>> RunAsync(
        IRoomRepository rooms,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        string code,
        Func<GamingStation, Task<Result>> change,
        CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<StationView>.Fail(adminId.Violation));
        }

        return unitOfWork.RunAsync(async () =>
        {
            GamingStation? station = await rooms.FindStationAsync(code, cancellationToken);
            if (station is null || station.Status == StationStatus.Removed)
            {
                return Result<StationView>.Fail(Permissions.NotFound($"Pelipistettä {code} ei ole."));
            }

            Result changed = await change(station);
            return changed.IsFailure ? Result<StationView>.Fail(changed.Violation) : Result<StationView>.Ok(StationView.From(station));
        }, cancellationToken);
    }
}
