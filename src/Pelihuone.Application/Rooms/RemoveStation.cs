using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Poista pelipiste (spec 007 kriteerit 10 ja 11). Toteuttaa säännön 26: pistettä, jolla on tulevia tai käynnissä olevia
/// voimassa olevia varauksia, ei poisteta; admin peruu ne ensin.
/// </summary>
public sealed class RemoveStation
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Pelipisteet.</param>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public RemoveStation(IRoomRepository rooms, IBookingRepository bookings, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _bookings = bookings;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Poistaa pisteen pysyvästi.
    /// </summary>
    /// <param name="command">Tunnus.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Poistettu piste tai sääntövirhe.</returns>
    public Task<Result<StationView>> Execute(RemoveStationCommand command, CancellationToken cancellationToken) =>
        StationChanges.RunAsync(_rooms, _unitOfWork, _currentUser, command.Code, async station =>
        {
            DateTimeOffset now = _clock.Now();
            int upcoming = (await _bookings.FindActiveOverlappingAsync(now, DateTimeOffset.MaxValue, cancellationToken))
                .Count(b => b.StationCode == station.Code && b.IsActive(now));
            if (upcoming > 0)
            {
                return Result.Fail(new RuleViolation(
                    RuleCodes.StationHasBookings,
                    $"Pisteellä {station.Code} on {upcoming} tulevaa varausta. Peru ne ennen poistoa.",
                    new Dictionary<string, string> { ["pelipiste"] = station.Code, ["varauksia"] = upcoming.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
            }

            return station.SetStatus(StationStatus.Removed);
        }, cancellationToken);
}
