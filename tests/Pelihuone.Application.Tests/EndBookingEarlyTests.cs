using Pelihuone.Application.Bookings;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Lopeta etuajassa -use casen testit: säännöt 11, 20 ja 21 (spec 003).
/// </summary>
public sealed class EndBookingEarlyTests
{
    private readonly TestWorld _world = new();

    /// <summary>Varaaja lopettaa oman käynnissä olevan varauksensa.</summary>
    [Fact]
    public async Task Lopeta_OmaKaynnissa_LoppuSiirtyy()
    {
        // spec 003 kriteeri 1
        Guid id = await BookAsync();
        _world.Clock.Set(Time.Monday(10, 20));

        Result<BookingView> ended = await End(_world.User123, id);

        Assert.Equal(Time.Monday(10, 30), ended.Value.End);
        Assert.Equal(Time.Monday(10, 20), ended.Value.EndedEarlyAt);
        Assert.Equal(BookingState.Active, ended.Value.State);
    }

    /// <summary>Toisen opiskelijan varausta ei lopeteta; admin lopettaa kenen tahansa.</summary>
    [Fact]
    public async Task Lopeta_ToisenVaraus_VainAdmin()
    {
        // spec 003 kriteeri 7
        Guid id = await BookAsync();
        _world.Clock.Set(Time.Monday(10, 20));

        Result<BookingView> byOther = await End(_world.User456, id);
        Result<BookingView> byAdmin = await End(_world.Admin900, id);

        Assert.Equal(RuleCodes.Forbidden, byOther.Violation.Code);
        Assert.True(byAdmin.IsSuccess);
        Assert.Equal(_world.Admin900, _world.Database.Bookings.Single().EndedEarlyBy);
    }

    /// <summary>Alkamatonta varausta ei lopeteta.</summary>
    [Fact]
    public async Task Lopeta_Alkamaton_HylkaaEiKaynnissa()
    {
        // spec 003 kriteeri 6
        Guid id = await BookAsync();

        Assert.Equal(RuleCodes.NotInProgress, (await End(_world.User123, id)).Violation.Code);
    }

    /// <summary>Lopetettua varausta ei lopeteta uudelleen, ei adminkaan; lopettaja ja loppu pysyvät.</summary>
    [Fact]
    public async Task Lopeta_JoLopetettu_HylkaaJoLopetettu()
    {
        // spec 003 kriteeri 12
        Guid id = await BookAsync();
        _world.Clock.Set(Time.Monday(10, 20));
        await End(_world.User123, id);
        _world.Clock.Set(Time.Monday(10, 25));

        Assert.Equal(RuleCodes.AlreadyEnded, (await End(_world.User123, id)).Violation.Code);
        Assert.Equal(RuleCodes.AlreadyEnded, (await End(_world.Admin900, id)).Violation.Code);
        Booking stored = _world.Database.Bookings.Single();
        Assert.Equal(_world.User123, stored.EndedEarlyBy);
        Assert.Equal(Time.Monday(10, 30), stored.Slot.End);
    }

    /// <summary>Tuntematon varaus ja vierailija hylätään.</summary>
    [Fact]
    public async Task Lopeta_TuntematonTaiVierailija_Hylataan()
    {
        Guid id = await BookAsync();

        Assert.Equal(RuleCodes.NotFound, (await End(_world.User123, Guid.NewGuid())).Violation.Code);
        Assert.Equal(
            RuleCodes.AuthenticationRequired,
            (await _world.Visitor.EndBookingEarly.Execute(new EndBookingEarlyCommand(id), CancellationToken.None)).Violation.Code);
    }

    private async Task<Guid> BookAsync() =>
        (await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11))).Value.Id;

    private Task<Result<BookingView>> End(Guid userId, Guid bookingId) =>
        _world.As(userId).EndBookingEarly.Execute(new EndBookingEarlyCommand(bookingId), CancellationToken.None);
}
