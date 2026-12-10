using Pelihuone.Application.Events;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Notifications;

/// <summary>
/// Tallentaa ilmoitukset jonoon samassa yksikössä kuin muutoksen (sääntö 27, ADR 0007). Ei lähetä mitään (kielto 12).
/// Vastaanottajat: tapahtumasta käyttäjät, joilla tapahtumailmoitukset ovat päällä; perutusta varauksesta varaaja aina;
/// estosta estetty; vikailmoituksesta adminit. Kukaan ei saa ilmoitusta omasta toimestaan.
/// </summary>
public sealed class NotificationOutbox
{
    private readonly INotificationRepository _notifications;
    private readonly IUserRepository _users;

    /// <summary>
    /// Luo jonon.
    /// </summary>
    /// <param name="notifications">Ilmoitusjono.</param>
    /// <param name="users">Käyttäjät (vastaanottajat ja kieli).</param>
    public NotificationOutbox(INotificationRepository notifications, IUserRepository users)
    {
        _notifications = notifications;
        _users = users;
    }

    /// <summary>
    /// Tapahtuma järjestetty: perutut varaajat saavat perumisilmoituksen, muut tapahtumailmoituksen.
    /// </summary>
    /// <param name="roomEvent">Tapahtuma.</param>
    /// <param name="cancelled">Tapahtuman perumat varaukset.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä.</returns>
    internal async Task RoomEventOrganizedAsync(RoomEvent roomEvent, IReadOnlyList<CancelledBooking> cancelled, GameRoom room, DateTimeOffset now, CancellationToken cancellationToken)
    {
        IReadOnlyList<User> users = await _users.ListAllAsync(cancellationToken);
        Dictionary<Guid, User> byId = users.ToDictionary(u => u.Id);
        HashSet<Guid> bookers = [];
        foreach (CancelledBooking booking in cancelled)
        {
            bookers.Add(booking.UserId);
            if (booking.UserId != roomEvent.OrganizerId && byId.TryGetValue(booking.UserId, out User? booker))
            {
                Enqueue(booker, NotificationKind.BookingCancelledByRoomEvent, now, NotificationTexts.BookingCancelledByRoomEvent(
                    booker.Language, booking.StationCode, booking.Start, booking.End, roomEvent.Name, room));
            }
        }

        foreach (User user in users.Where(u => u.WantsEventNotifications && u.Id != roomEvent.OrganizerId && !bookers.Contains(u.Id)))
        {
            Enqueue(user, NotificationKind.RoomEventOrganized, now, NotificationTexts.RoomEventOrganized(
                user.Language, roomEvent.Name, roomEvent.Slot.Start, roomEvent.Slot.End, room));
        }
    }

    /// <summary>
    /// Tapahtuma peruttu: käyttäjät, joilla tapahtumailmoitukset ovat päällä, paitsi peruja.
    /// </summary>
    /// <param name="roomEvent">Peruttu tapahtuma.</param>
    /// <param name="cancelledBy">Peruja.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä.</returns>
    internal async Task RoomEventCancelledAsync(RoomEvent roomEvent, Guid cancelledBy, GameRoom room, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (User user in (await _users.ListAllAsync(cancellationToken)).Where(u => u.WantsEventNotifications && u.Id != cancelledBy))
        {
            Enqueue(user, NotificationKind.RoomEventCancelled, now, NotificationTexts.RoomEventCancelled(
                user.Language, roomEvent.Name, roomEvent.Slot.Start, roomEvent.Slot.End, room));
        }
    }

    /// <summary>
    /// Admin perui toisen varauksen: varaaja saa ilmoituksen.
    /// </summary>
    /// <param name="booking">Peruttu varaus.</param>
    /// <param name="cancelledBy">Peruja.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä.</returns>
    internal async Task BookingCancelledByAdminAsync(Booking booking, Guid cancelledBy, GameRoom room, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (booking.UserId == cancelledBy || await _users.FindByIdAsync(booking.UserId, cancellationToken) is not User booker)
        {
            return;
        }

        Enqueue(booker, NotificationKind.BookingCancelledByAdmin, now, NotificationTexts.BookingCancelledByAdmin(
            booker.Language, booking.StationCode, booking.Slot.Start, booking.Slot.End, room));
    }

    /// <summary>
    /// Esto asetettu: estetty saa yhden ilmoituksen eston lopusta, syystä ja perutuista varauksista.
    /// </summary>
    /// <param name="suspension">Esto.</param>
    /// <param name="cancelled">Eston perumat varaukset.</param>
    /// <param name="room">Pelihuone (aikavyöhyke).</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä.</returns>
    internal async Task SuspendedAsync(Suspension suspension, IReadOnlyList<CancelledBooking> cancelled, GameRoom room, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (suspension.UserId == suspension.CreatedBy || await _users.FindByIdAsync(suspension.UserId, cancellationToken) is not User user)
        {
            return;
        }

        Enqueue(user, NotificationKind.Suspended, now, NotificationTexts.Suspended(
            user.Language, suspension.End, suspension.Reason, cancelled.Select(b => (b.StationCode, b.Start, b.End)).ToList(), room));
    }

    /// <summary>
    /// Vikailmoitus: adminit paitsi ilmoittaja.
    /// </summary>
    /// <param name="report">Vikailmoitus.</param>
    /// <param name="reporterName">Ilmoittajan näyttönimi.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä.</returns>
    internal async Task FaultReportedAsync(FaultReport report, string? reporterName, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (User admin in (await _users.FindByRoleAsync(Role.Admin, cancellationToken)).Where(u => u.Id != report.UserId))
        {
            Enqueue(admin, NotificationKind.FaultReported, now, NotificationTexts.FaultReported(admin.Language, report.StationCode, report.Description, reporterName));
        }
    }

    private void Enqueue(User recipient, NotificationKind kind, DateTimeOffset now, (string Subject, string Body) text)
    {
        // Tekstit ovat tämän luokan omia ja rajattuja; virhe tässä on ohjelmointivirhe, ei sääntövirhe.
        Notification notification = Notification.Create(recipient.Id, kind, recipient.Language, text.Subject, text.Body, now).Value;
        _notifications.Add(notification);
    }
}
