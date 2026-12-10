using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Kytke tapahtumailmoitukset päälle tai pois (spec 011 kriteeri 13). Omaa varausta koskeva ilmoitus tulee aina (sääntö 27).
/// </summary>
public sealed class SetNotificationPreference
{
    private readonly IUserRepository _users;
    private readonly IRoomRepository _rooms;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Huoneen säännöt näkymää varten.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public SetNotificationPreference(IUserRepository users, IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _users = users;
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa valinnan.
    /// </summary>
    /// <param name="command">Halutaanko tapahtumailmoitukset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Oma tili tai sääntövirhe.</returns>
    public Task<Result<OwnAccountView>> Execute(SetNotificationPreferenceCommand command, CancellationToken cancellationToken) =>
        OwnAccountChange.RunAsync(_users, _rooms, _unitOfWork, _currentUser, user =>
        {
            user.SetEventNotifications(command.EventNotifications);
            return Result.Ok();
        }, cancellationToken);
}
