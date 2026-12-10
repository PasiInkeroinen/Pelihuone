using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Settings;

/// <summary>
/// Merkitse poikkeuspäivä (spec 008 kriteerit 4, 5 ja 7). Jo tehdyt varaukset pysyvät (havainnot.md, X15).
/// </summary>
public sealed class SetOpeningException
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
    public SetOpeningException(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa poikkeuspäivän; saman päivän aiempi poikkeus korvautuu.
    /// </summary>
    /// <param name="command">Päivä ja ajat.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Asetukset tai sääntövirhe.</returns>
    public Task<Result<SettingsView>> Execute(SetOpeningExceptionCommand command, CancellationToken cancellationToken) =>
        RoomSettingsChange.RunAsync(_rooms, _unitOfWork, _currentUser, room =>
        {
            Result<OpeningException> exception = OpeningException.Create(command.Day, command.Opens, command.Closes);
            return exception.IsFailure ? Result.Fail(exception.Violation) : room.SetOpeningException(exception.Value);
        }, cancellationToken);
}
