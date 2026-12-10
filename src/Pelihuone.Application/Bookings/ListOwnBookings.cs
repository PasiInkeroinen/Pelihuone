using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Omat varaukset (spec 004 kriteeri 17): tulevat ja käynnissä olevat voimassa olevat varaukset alkuhetken mukaan. Sääntö 21: vain omat.
/// </summary>
public sealed class ListOwnBookings
{
    private readonly IBookingRepository _bookings;
    private readonly IUserRepository _users;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public ListOwnBookings(IBookingRepository bookings, IUserRepository users, IClock clock, ICurrentUser currentUser)
    {
        _bookings = bookings;
        _users = users;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Listaa omat varaukset sivu kerrallaan.
    /// </summary>
    /// <param name="query">Sivu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Sivu varauksia tai sääntövirhe.</returns>
    public async Task<Result<Page<BookingView>>> Execute(ListOwnBookingsQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Result<Page<BookingView>>.Fail(userId.Violation);
        }

        Result paging = Paging.Check(query.PageNumber, query.PageSize);
        if (paging.IsFailure)
        {
            return Result<Page<BookingView>>.Fail(paging.Violation);
        }

        DateTimeOffset now = _clock.Now();
        List<Booking> own = (await _bookings.FindActiveForUserAsync(userId.Value, now, DateTimeOffset.MaxValue, cancellationToken))
            .Where(b => b.IsActive(now))
            .OrderBy(b => b.Slot.Start)
            .ToList();
        User? user = await _users.FindByIdAsync(userId.Value, cancellationToken);
        List<BookingView> items = own
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(b => BookingView.From(b, user?.DisplayName, now))
            .ToList();
        return Result<Page<BookingView>>.Ok(new Page<BookingView>(items, query.PageNumber, query.PageSize, own.Count));
    }
}
