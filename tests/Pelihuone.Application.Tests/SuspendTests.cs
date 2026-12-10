using Pelihuone.Application.Access;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Estä käyttäjä -use casen testit: sääntö 19 ja 20 (spec 008).
/// </summary>
public sealed class SuspendTests
{
    private readonly TestWorld _world = new();

    /// <summary>Esto peruu eston ajalle osuvat alkamattomat varaukset syyllä esto; muut pysyvät.</summary>
    [Fact]
    public async Task Esta_VarauksiaEstonAjalla_PeruuVainNe()
    {
        // spec 008 kriteeri 17
        Guid tuesday = (await _world.As(_world.User456).Book("PC-4", Time.Tuesday(10), Time.Tuesday(11))).Value.Id;
        Guid wednesday = (await _world.As(_world.User456).Book("PC-4", Time.Local(2027, 1, 13, 10), Time.Local(2027, 1, 13, 11))).Value.Id;

        Result<SuspensionView> suspended = await Suspend(Time.Tuesday(0), Time.Local(2027, 1, 13, 0));

        Assert.Equal([tuesday], suspended.Value.CancelledBookings.Select(b => b.BookingId));
        Assert.Equal(CancellationReason.Suspension, _world.Database.Bookings.Single(b => b.Id == tuesday).CancellationReason);
        Assert.Equal(BookingStatus.Active, _world.Database.Bookings.Single(b => b.Id == wednesday).Status);
    }

    /// <summary>Alkanut varaus pysyy (sääntö 9).</summary>
    [Fact]
    public async Task Esta_AlkanutVaraus_Pysyy()
    {
        // spec 008 kriteeri 18
        Guid started = (await _world.As(_world.User456).Book("PC-4", Time.Monday(8), Time.Monday(9))).Value.Id;
        _world.Clock.Set(Time.Monday(8, 30));

        Result<SuspensionView> suspended = await Suspend(Time.Monday(8, 30), Time.Tuesday(0));

        Assert.Empty(suspended.Value.CancelledBookings);
        Assert.Equal(BookingStatus.Active, _world.Database.Bookings.Single(b => b.Id == started).Status);
    }

    /// <summary>Estetty saa yhden ilmoituksen, jossa ovat eston loppu, syy ja perutut varaukset.</summary>
    [Fact]
    public async Task Esta_Ilmoitus_YksiEstetylle()
    {
        // spec 011 kriteeri 5
        await _world.As(_world.User456).Book("PC-4", Time.Tuesday(10), Time.Tuesday(11));

        await Suspend(Time.Tuesday(0), Time.Local(2027, 1, 13, 0));

        Notification notification = Assert.Single(_world.Database.Notifications);
        Assert.Equal(_world.User456, notification.RecipientId);
        Assert.Equal(NotificationKind.Suspended, notification.Kind);
        Assert.Contains("Myöhästely", notification.Body, StringComparison.Ordinal);
        Assert.Contains("PC-4 ti 12.1.2027 klo 10.00–11.00", notification.Body, StringComparison.Ordinal);
    }

    /// <summary>Opiskelija ei estä.</summary>
    [Fact]
    public async Task Esta_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 008 kriteeri 21
        Result<SuspensionView> suspended = await _world.As(_world.User123).Suspend.Execute(
            new SuspendCommand(_world.User456, Time.Tuesday(0), Time.Local(2027, 1, 13, 0), null), CancellationToken.None);

        Assert.Equal(RuleCodes.Forbidden, suspended.Violation.Code);
    }

    private Task<Result<SuspensionView>> Suspend(DateTimeOffset start, DateTimeOffset end) =>
        _world.As(_world.Admin900).Suspend.Execute(new SuspendCommand(_world.User456, start, end, "Myöhästely"), CancellationToken.None);
}
