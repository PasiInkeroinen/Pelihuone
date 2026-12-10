using Pelihuone.Application.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Lue varaus -use casen testit: säännöt 20 ja 21.
/// </summary>
public sealed class GetBookingTests
{
    private readonly TestWorld _world = new();

    /// <summary>Oman varauksen voi lukea, toisen opiskelijan ei, admin voi.</summary>
    [Fact]
    public async Task Lue_OmaToisenJaAdmin_VainOmaJaAdmin()
    {
        // spec 001 kriteeri 49
        Guid id = (await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11))).Value.Id;

        Result<BookingView> own = await Get(_world.User123, id);
        Result<BookingView> other = await Get(_world.User456, id);
        Result<BookingView> admin = await Get(_world.Admin900, id);

        Assert.True(own.IsSuccess);
        Assert.Equal(RuleCodes.Forbidden, other.Violation.Code);
        Assert.Equal("Pelaaja 123", admin.Value.DisplayName);
    }

    /// <summary>Vierailija ei lue varauksia.</summary>
    [Fact]
    public async Task Lue_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        Result<BookingView> booking = await _world.Visitor.GetBooking.Execute(new GetBookingQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(RuleCodes.AuthenticationRequired, booking.Violation.Code);
    }

    /// <summary>Sallitut toiminnot lasketaan palvelimen kellosta: ennen alkua peru, siirrä ja pidennä, käynnissä lopeta (ADR 0010).</summary>
    [Fact]
    public async Task Lue_Toiminnot_KellonJaTilanMukaan()
    {
        // spec 004 kriteeri 21, spec 003 kriteeri 11
        Guid id = (await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11))).Value.Id;
        BookingAction[] change = [BookingAction.Cancel, BookingAction.Move, BookingAction.Extend];

        Assert.Equal(change, (await Get(_world.User123, id)).Value.Actions);
        Assert.Equal(change, (await Get(_world.Admin900, id)).Value.Actions);
        _world.Clock.Set(Time.Monday(10, 20));
        Assert.Equal([BookingAction.EndEarly], (await Get(_world.User123, id)).Value.Actions);
        Assert.Equal([BookingAction.EndEarly], (await Get(_world.Admin900, id)).Value.Actions);
        _world.Clock.Set(Time.Monday(11, 5));
        Assert.Empty((await Get(_world.User123, id)).Value.Actions);
    }

    /// <summary>Perutulla varauksella ei ole toimintoja.</summary>
    [Fact]
    public async Task Lue_Peruttu_EiToimintoja()
    {
        // spec 004 kriteeri 21
        Guid id = (await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11))).Value.Id;

        Result<BookingView> cancelled = await _world.As(_world.User123).CancelBooking.Execute(new CancelBookingCommand(id), CancellationToken.None);

        Assert.Empty(cancelled.Value.Actions);
        Assert.Empty((await Get(_world.User123, id)).Value.Actions);
    }

    private Task<Result<BookingView>> Get(Guid userId, Guid bookingId) =>
        _world.As(userId).GetBooking.Execute(new GetBookingQuery(bookingId), CancellationToken.None);
}
