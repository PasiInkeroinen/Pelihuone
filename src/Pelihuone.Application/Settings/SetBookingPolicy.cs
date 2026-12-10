using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Settings;

/// <summary>
/// Aseta varausasetukset (spec 008 kriteerit 8–10 ja 22; tilaus Y4, X14). Sääntö 5 tarkistetaan; uudet varaukset tarkistetaan uusilla arvoilla
/// ilman uudelleenkäännöstä (kielto 9), vanhat eivät muutu.
/// </summary>
public sealed class SetBookingPolicy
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
    public SetBookingPolicy(IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Asettaa varausasetukset.
    /// </summary>
    /// <param name="command">Uudet arvot.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Asetukset tai sääntövirhe <c>virheelliset-asetukset</c>.</returns>
    public Task<Result<SettingsView>> Execute(SetBookingPolicyCommand command, CancellationToken cancellationToken) =>
        RoomSettingsChange.RunAsync(_rooms, _unitOfWork, _currentUser, room =>
        {
            Result<BookingPolicy> policy = BookingPolicy.Create(command.TimeUnit, command.MinimumDuration, command.MaximumDuration, command.DailyQuota, command.BookingHorizon);
            return policy.IsFailure ? Result.Fail(policy.Violation) : room.ChangePolicy(policy.Value);
        }, cancellationToken);
}
