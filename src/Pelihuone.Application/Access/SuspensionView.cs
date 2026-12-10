using Pelihuone.Application.Events;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Asetettu esto ja sen perumat varaukset (spec 008 kriteeri 17).
/// </summary>
/// <param name="Id">Eston tunniste.</param>
/// <param name="UserId">Estetty käyttäjä.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="Reason">Syy.</param>
/// <param name="CancelledBookings">Perutut varaukset: kenelle pitäisi ilmoittaa.</param>
public sealed record SuspensionView(Guid Id, Guid UserId, DateTimeOffset Start, DateTimeOffset End, string Reason, IReadOnlyList<CancelledBooking> CancelledBookings)
{
    /// <summary>
    /// Muodostaa näkymän.
    /// </summary>
    /// <param name="suspension">Esto.</param>
    /// <param name="cancelled">Perutut varaukset.</param>
    /// <returns>Näkymä.</returns>
    public static SuspensionView From(Suspension suspension, IReadOnlyList<CancelledBooking> cancelled) =>
        new(suspension.Id, suspension.UserId, suspension.Start, suspension.End, suspension.Reason, cancelled);
}
