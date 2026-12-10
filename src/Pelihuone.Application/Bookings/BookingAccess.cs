using Pelihuone.Application.Shared;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Sääntö 21: opiskelija muuttaa vain omia varauksiaan, admin kenen tahansa.
/// </summary>
internal static class BookingAccess
{
    /// <summary>
    /// Hakee varauksen, jota pyynnön tekijä saa muuttaa.
    /// </summary>
    /// <param name="bookings">Varaukset.</param>
    /// <param name="bookingId">Varauksen tunniste.</param>
    /// <param name="userId">Pyynnön tekijä.</param>
    /// <param name="role">Tekijän rooli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Varaus tai sääntövirhe <c>ei-loydy</c> tai <c>ei-oikeutta</c>.</returns>
    internal static async Task<Result<Booking>> FindChangeableAsync(IBookingRepository bookings, Guid bookingId, Guid userId, Role role, CancellationToken cancellationToken)
    {
        Booking? booking = await bookings.FindByIdAsync(bookingId, cancellationToken);
        if (booking is null)
        {
            return Result<Booking>.Fail(Permissions.NotFound("Varausta ei ole."));
        }

        if (booking.UserId != userId && role != Role.Admin)
        {
            return Result<Booking>.Fail(Permissions.Forbidden("Voit muuttaa vain omia varauksiasi."));
        }

        return Result<Booking>.Ok(booking);
    }
}
