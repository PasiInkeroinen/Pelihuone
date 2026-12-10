using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Settings;

/// <summary>
/// Poista poikkeuspäivä (spec 008 kriteeri 6): päivä noudattaa taas viikonpäivän aikaa.
/// </summary>
public sealed class RemoveOpeningException
{
    private readonly IRoomRepository _rooms;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelihuone.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public RemoveOpeningException(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Poistaa poikkeuspäivän.
    /// </summary>
    /// <param name="command">Päivä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Asetukset tai sääntövirhe, jos poikkeusta ei ole.</returns>
    public Task<Result<SettingsView>> Execute(RemoveOpeningExceptionCommand command, CancellationToken cancellationToken) =>
        RoomSettingsChange.RunAsync(_rooms, _unitOfWork, _currentUser, room => room.RemoveOpeningException(command.Day), cancellationToken);
}
