using Pelihuone.Application.Bookings;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Siirrä varaus -use casen testit: säännöt 12, 14 (ei itsensä kanssa), 15, 19 ja 21 (spec 004).
/// </summary>
public sealed class MoveBookingTests
{
    private readonly TestWorld _world = new();

    /// <summary>Siirto osittain oman vanhan välin päälle onnistuu.</summary>
    [Fact]
    public async Task Siirra_OmanVanhanValinPaalle_Onnistuu()
    {
        // spec 004 kriteeri 4
        Guid id = await BookAsync();

        Result<BookingView> moved = await Move(_world.User123, id, Time.Monday(10, 30), Time.Monday(11, 30));

        Assert.Equal(Time.Monday(10, 30), moved.Value.Start);
    }

    /// <summary>Päällekkäinen toisen varaus hylkää siirron, eikä varaus muutu.</summary>
    [Fact]
    public async Task Siirra_ToisenVarauksenPaalle_HylkaaEikaMuuta()
    {
        // spec 004 kriteeri 3
        Guid id = await BookAsync();
        await _world.As(_world.User456).Book("PC-4", Time.Monday(12), Time.Monday(13));

        Result<BookingView> moved = await Move(_world.User123, id, Time.Monday(12, 30), Time.Monday(13, 30));

        Assert.Equal(RuleCodes.OverlappingBooking, moved.Violation.Code);
        Assert.Equal(Time.Monday(10), _world.Database.Bookings.Single(b => b.Id == id).Slot.Start);
    }

    /// <summary>Alkanutta ei siirretä, vaikka uusi aika olisi muutenkin virheellinen.</summary>
    [Fact]
    public async Task Siirra_Alkanut_HylkaaJoAlkanutEnnenMuitaSaantoja()
    {
        // spec 004 kriteeri 7
        Guid id = await BookAsync();
        _world.Clock.Set(Time.Monday(10, 15));

        Assert.Equal(RuleCodes.AlreadyStarted, (await Move(_world.User123, id, Time.Monday(15, 30), Time.Monday(16, 30))).Violation.Code);
    }

    /// <summary>Toisen opiskelijan varausta ei siirretä; admin voi.</summary>
    [Fact]
    public async Task Siirra_ToisenVaraus_VainAdmin()
    {
        // spec 004 kriteerit 12 ja 13
        Guid id = await BookAsync();

        Assert.Equal(RuleCodes.Forbidden, (await Move(_world.User456, id, Time.Monday(12), Time.Monday(13))).Violation.Code);
        Assert.True((await Move(_world.Admin900, id, Time.Monday(12), Time.Monday(13))).IsSuccess);
    }

    /// <summary>Estetty ei siirrä.</summary>
    [Fact]
    public async Task Siirra_Estetty_HylkaaKayttajaEstetty()
    {
        // spec 004 kriteeri 19
        Guid id = await BookAsync();
        _world.Database.Suspensions.Add(Suspension.Create(_world.User123, Time.Monday(9), Time.Monday(15), null, _world.Admin900, _world.Clock.Now()).Value);

        Assert.Equal(RuleCodes.UserSuspended, (await Move(_world.User123, id, Time.Monday(12), Time.Monday(13))).Violation.Code);
    }

    private async Task<Guid> BookAsync() =>
        (await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11))).Value.Id;

    private Task<Result<BookingView>> Move(Guid userId, Guid bookingId, DateTimeOffset start, DateTimeOffset end) =>
        _world.As(userId).MoveBooking.Execute(new MoveBookingCommand(bookingId, null, start, end, null), CancellationToken.None);
}
