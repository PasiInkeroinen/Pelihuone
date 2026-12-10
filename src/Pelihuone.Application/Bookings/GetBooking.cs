using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Lue yksi varaus (spec 001 kriteeri 49). Toteuttaa säännöt 20 ja 21: oma varaus tai admin.
/// </summary>
public sealed class GetBooking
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
    public GetBooking(IBookingRepository bookings, IUserRepository users, IClock clock, ICurrentUser currentUser)
    {
        _bookings = bookings;
        _users = users;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Lukee varauksen.
    /// </summary>
    /// <param name="query">Varauksen tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Varaus tai sääntövirhe <c>kirjautuminen-puuttuu</c>, <c>ei-loydy</c> tai <c>ei-oikeutta</c>.</returns>
    public async Task<Result<BookingView>> Execute(GetBookingQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Result<BookingView>.Fail(userId.Violation);
        }

        Booking? booking = await _bookings.FindByIdAsync(query.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingView>.Fail(Permissions.NotFound("Varausta ei ole."));
        }

        if (booking.UserId != userId.Value && _currentUser.Role != Role.Admin)
        {
            return Result<BookingView>.Fail(Permissions.Forbidden("Voit katsoa vain omia varauksiasi."));
        }

        User? booker = await _users.FindByIdAsync(booking.UserId, cancellationToken);
        return Result<BookingView>.Ok(BookingView.From(booking, booker?.DisplayName, _clock.Now()));
    }
}
