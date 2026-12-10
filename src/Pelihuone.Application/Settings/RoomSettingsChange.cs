using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Settings;

/// <summary>
/// Yhteinen kulku pelihuoneen asetusten muutoksille: vain admin (sääntö 20), yksi yksikkö. Vanhat varaukset eivät muutu.
/// </summary>
internal static class RoomSettingsChange
{
    /// <summary>
    /// Ajaa muutoksen pelihuoneelle.
    /// </summary>
    /// <param name="rooms">Pelihuone.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    /// <param name="change">Muutos.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Asetukset muutoksen jälkeen tai sääntövirhe.</returns>
    internal static Task<Result<SettingsView>> RunAsync(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser, Func<GameRoom, Result> change, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<SettingsView>.Fail(adminId.Violation));
        }

        return unitOfWork.RunAsync(async () =>
        {
            GameRoom room = await rooms.GetRoomAsync(cancellationToken);
            Result changed = change(room);
            return changed.IsFailure ? Result<SettingsView>.Fail(changed.Violation) : Result<SettingsView>.Ok(SettingsView.From(room));
        }, cancellationToken);
    }
}
