using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Settings;

/// <summary>
/// Aseta aukioloajat (spec 008 kriteerit 2 ja 3). Sääntö 2 käyttää uusia aikoja heti; vanhat varaukset eivät muutu.
/// </summary>
public sealed class SetOpeningHours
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
    public SetOpeningHours(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa aukioloajat.
    /// </summary>
    /// <param name="command">Päivät ja ajat.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Asetukset tai sääntövirhe <c>virheelliset-asetukset</c>.</returns>
    public Task<Result<SettingsView>> Execute(SetOpeningHoursCommand command, CancellationToken cancellationToken) =>
        RoomSettingsChange.RunAsync(_rooms, _unitOfWork, _currentUser, room =>
        {
            Result<OpeningHours> hours = OpeningHours.Create(command.Days);
            return hours.IsFailure ? Result.Fail(hours.Violation) : room.ChangeOpeningHours(hours.Value);
        }, cancellationToken);
}
