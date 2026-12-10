using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Varaus vastausta varten (rajapinta.md, Varaus-vastaus). Varaaja näkyy vain tunnisteena ja näyttönimenä (sääntö 25).
/// Näkymä annetaan vain varaajalle ja adminille (sääntö 21), joten sallitut toiminnot riippuvat vain varauksesta ja nyt-hetkestä.
/// </summary>
/// <param name="Id">Varauksen tunniste.</param>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="Mode">Switch-varauksen käyttötapa tai <c>null</c>.</param>
/// <param name="State">Tila hetkellä nyt.</param>
/// <param name="UserId">Varaajan tunniste.</param>
/// <param name="DisplayName">Varaajan näyttönimi.</param>
/// <param name="CancellationReason">Perumisen syy tai <c>null</c>.</param>
/// <param name="EndedEarlyAt">Etuajassa lopettamisen hetki tai <c>null</c> (sääntö 11).</param>
/// <param name="Actions">Toiminnot, jotka pyytäjä voi tehdä nyt (ADR 0010).</param>
public sealed record BookingView(
    Guid Id,
    string StationCode,
    DateTimeOffset Start,
    DateTimeOffset End,
    SwitchMode? Mode,
    BookingState State,
    Guid UserId,
    string? DisplayName,
    CancellationReason? CancellationReason,
    DateTimeOffset? EndedEarlyAt,
    IReadOnlyList<BookingAction> Actions)
{
    /// <summary>
    /// Muodostaa näkymän varauksesta.
    /// </summary>
    /// <param name="booking">Varaus.</param>
    /// <param name="displayName">Varaajan näyttönimi.</param>
    /// <param name="now">Nyt-hetki, josta tila ja toiminnot lasketaan.</param>
    /// <returns>Näkymä.</returns>
    public static BookingView From(Booking booking, string? displayName, DateTimeOffset now) =>
        new(booking.Id, booking.StationCode, booking.Slot.Start, booking.Slot.End, booking.Mode, booking.StatusAt(now), booking.UserId, displayName, booking.CancellationReason, booking.EndedEarlyAt, ActionsAt(booking, now));

    // Samat tarkistukset kuin toiminnoissa itsessään (Cancel, Move, Extend ja EndEarly), jotta lista ei eroa niistä (ADR 0010).
    private static List<BookingAction> ActionsAt(Booking booking, DateTimeOffset now)
    {
        List<BookingAction> actions = [];
        if (booking.CanChange(now).IsSuccess)
        {
            actions.AddRange([BookingAction.Cancel, BookingAction.Move, BookingAction.Extend]);
        }

        if (booking.CanEndEarly(now).IsSuccess)
        {
            actions.Add(BookingAction.EndEarly);
        }

        return actions;
    }
}
