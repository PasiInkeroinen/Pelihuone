using Pelihuone.Application.Bookings;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Peru varaus -use casen testit: säännöt 9, 20 ja 21.
/// </summary>
public sealed class CancelBookingTests
{
    private readonly TestWorld _world = new();

    /// <summary>Varaaja peruu oman varauksensa ennen alkua.</summary>
    [Fact]
    public async Task Peru_OmaEnnenAlkua_PerutaanSyyllaVaraaja()
    {
        Guid id = await BookAsync();

        Result<BookingView> cancelled = await Cancel(_world.User123, id);

        Assert.Equal(BookingState.Cancelled, cancelled.Value.State);
        Assert.Equal(CancellationReason.Booker, cancelled.Value.CancellationReason);
    }

    /// <summary>Toisen opiskelijan varausta ei voi perua.</summary>
    [Fact]
    public async Task Peru_ToisenVaraus_HylkaaEiOikeutta()
    {
        Guid id = await BookAsync();

        Result<BookingView> cancelled = await Cancel(_world.User456, id);

        Assert.Equal(RuleCodes.Forbidden, cancelled.Violation.Code);
        Assert.Equal(BookingStatus.Active, _world.Database.Bookings.Single().Status);
    }

    /// <summary>Admin peruu kenen tahansa varauksen.</summary>
    [Fact]
    public async Task Peru_AdminToisenVaraus_PerutaanSyyllaAdmin()
    {
        Guid id = await BookAsync();

        Result<BookingView> cancelled = await Cancel(_world.Admin900, id);

        Assert.Equal(CancellationReason.Admin, cancelled.Value.CancellationReason);
    }

    /// <summary>Adminin perumasta varauksesta varaaja saa ilmoituksen; omasta perumisesta ei synny ilmoitusta.</summary>
    [Fact]
    public async Task Peru_AdminVaiOma_IlmoitusVainAdmininPerumasta()
    {
        // spec 011 kriteeri 4
        Guid byAdmin = await BookAsync();
        Guid own = (await _world.As(_world.User123).Book("PC-5", Time.Monday(12), Time.Monday(13))).Value.Id;

        await Cancel(_world.Admin900, byAdmin);
        await Cancel(_world.User123, own);

        Notification notification = Assert.Single(_world.Database.Notifications);
        Assert.Equal(_world.User123, notification.RecipientId);
        Assert.Equal(NotificationKind.BookingCancelledByAdmin, notification.Kind);
    }

    /// <summary>Alkanutta varausta ei voi perua, ei adminkaan.</summary>
    [Fact]
    public async Task Peru_AlunJalkeenAdmin_HylkaaJoAlkanut()
    {
        Guid id = await BookAsync();
        _world.Clock.Set(Time.Monday(10, 15));

        Result<BookingView> cancelled = await Cancel(_world.Admin900, id);

        Assert.Equal(RuleCodes.AlreadyStarted, cancelled.Violation.Code);
    }

    /// <summary>Tuntematon varaus hylätään.</summary>
    [Fact]
    public async Task Peru_TuntematonVaraus_HylkaaEiLoydy()
    {
        Assert.Equal(RuleCodes.NotFound, (await Cancel(_world.User123, Guid.NewGuid())).Violation.Code);
    }

    private async Task<Guid> BookAsync() =>
        (await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11))).Value.Id;

    private Task<Result<BookingView>> Cancel(Guid userId, Guid bookingId) =>
        _world.As(userId).CancelBooking.Execute(new CancelBookingCommand(bookingId), CancellationToken.None);
}
