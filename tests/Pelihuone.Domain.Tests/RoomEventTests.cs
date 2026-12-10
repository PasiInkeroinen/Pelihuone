using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Tapahtuman testit: sääntö 13 (aukioloaika, ei enimmäiskestoa, peru vain ennen alkua).
/// </summary>
public sealed class RoomEventTests
{
    /// <summary>Tapahtuma voi kestää koko aukiolopäivän.</summary>
    [Fact]
    public void Luo_KokoAukiolopaiva_Onnistuu()
    {
        // spec 002 kriteeri 5
        Result<RoomEvent> roomEvent = Create(Fixture.Local(2027, 1, 13, 7), Fixture.Local(2027, 1, 13, 16), Fixture.Now);

        Assert.True(roomEvent.IsSuccess);
        Assert.Equal(TimeSpan.FromHours(9), roomEvent.Value.Slot.Duration);
        Assert.True(roomEvent.Value.IsActive);
    }

    /// <summary>Sulkemisen yli jatkuva tapahtuma hylätään.</summary>
    [Fact]
    public void Luo_PaattyySulkemisenJalkeen_HylkaaSuljettu()
    {
        // spec 002 kriteeri 8
        Result<RoomEvent> roomEvent = Create(Fixture.Local(2027, 1, 12, 15), Fixture.Local(2027, 1, 12, 17), Fixture.Now);

        Assert.Equal(RuleCodes.Closed, roomEvent.Violation.Code);
    }

    /// <summary>Lauantaina ei järjestetä tapahtumaa.</summary>
    [Fact]
    public void Luo_Lauantai_HylkaaSuljettu()
    {
        // spec 002 kriteeri 9
        Result<RoomEvent> roomEvent = Create(Fixture.Local(2027, 1, 16, 10), Fixture.Local(2027, 1, 16, 14), Fixture.Now);

        Assert.Equal(RuleCodes.Closed, roomEvent.Violation.Code);
    }

    /// <summary>Mennyttä aikaa ei voi varata tapahtumalle.</summary>
    [Fact]
    public void Luo_Menneisyydessa_HylkaaMenneisyydessa()
    {
        // spec 002 kriteeri 10
        Result<RoomEvent> roomEvent = Create(Fixture.Monday(7), Fixture.Monday(8), Fixture.Now);

        Assert.Equal(RuleCodes.InThePast, roomEvent.Violation.Code);
    }

    /// <summary>Yli varaushorisontin ei voi järjestää.</summary>
    [Fact]
    public void Luo_YliHorisontin_HylkaaLiianKaukana()
    {
        // spec 002 kriteeri 11
        Result<RoomEvent> roomEvent = Create(Fixture.Local(2027, 3, 16, 10), Fixture.Local(2027, 3, 16, 14), Fixture.Now);

        Assert.Equal(RuleCodes.TooFarAhead, roomEvent.Violation.Code);
    }

    /// <summary>Tapahtumalla on nimi.</summary>
    [Fact]
    public void Luo_TyhjaNimi_HylkaaVirheellinenArvo()
    {
        TimeSlot slot = Fixture.Slot(Fixture.Local(2027, 1, 12, 13), Fixture.Local(2027, 1, 12, 16)).Value;

        Result<RoomEvent> roomEvent = RoomEvent.Create(" ", null, slot, Fixture.Admin900, Fixture.Room(), Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, roomEvent.Violation.Code);
    }

    /// <summary>Ennen alkua tapahtuman voi perua.</summary>
    [Fact]
    public void Peru_EnnenAlkua_EiEnaaVoimassa()
    {
        // spec 002 kriteeri 21
        RoomEvent roomEvent = Create(Fixture.Local(2027, 1, 12, 13), Fixture.Local(2027, 1, 12, 16), Fixture.Now).Value;

        Assert.True(roomEvent.Cancel(Fixture.Admin900, Fixture.Now).IsSuccess);
        Assert.False(roomEvent.IsActive);
    }

    /// <summary>Alkanutta tapahtumaa ei voi perua; kello siirretään alun yli.</summary>
    [Fact]
    public void Peru_Alkanut_HylkaaJoAlkanut()
    {
        // spec 002 kriteeri 23
        RoomEvent roomEvent = Create(Fixture.Local(2027, 1, 12, 13), Fixture.Local(2027, 1, 12, 16), Fixture.Now).Value;

        Result cancelled = roomEvent.Cancel(Fixture.Admin900, Fixture.Local(2027, 1, 12, 13, 30));

        Assert.Equal(RuleCodes.AlreadyStarted, cancelled.Violation.Code);
        Assert.True(roomEvent.IsActive);
    }

    /// <summary>Tapahtuman voi perua ennen alkua; sallitut toiminnot lasketaan tästä (ADR 0010).</summary>
    [Fact]
    public void VoikoPerua_EnnenAlkua_Onnistuu()
    {
        // spec 002 kriteeri 28
        RoomEvent roomEvent = Create(Fixture.Local(2027, 1, 12, 13), Fixture.Local(2027, 1, 12, 16), Fixture.Now).Value;

        Assert.True(roomEvent.CanCancel(Fixture.Now).IsSuccess);
        Assert.True(roomEvent.IsActive);
    }

    /// <summary>Alkanutta tai perutta tapahtumaa ei voi perua.</summary>
    [Fact]
    public void VoikoPerua_AlkanutTaiPeruttu_Hylataan()
    {
        // spec 002 kriteeri 28
        RoomEvent roomEvent = Create(Fixture.Local(2027, 1, 12, 13), Fixture.Local(2027, 1, 12, 16), Fixture.Now).Value;

        Assert.Equal(RuleCodes.AlreadyStarted, roomEvent.CanCancel(Fixture.Local(2027, 1, 12, 13)).Violation.Code);
        roomEvent.Cancel(Fixture.Admin900, Fixture.Now);
        Assert.Equal(RuleCodes.AlreadyCancelled, roomEvent.CanCancel(Fixture.Now).Violation.Code);
    }

    private static Result<RoomEvent> Create(DateTimeOffset start, DateTimeOffset end, DateTimeOffset now) =>
        RoomEvent.Create("Turnaus", "Kevään turnaus", Fixture.Slot(start, end).Value, Fixture.Admin900, Fixture.Room(), now);
}
