using Pelihuone.Application.Bookings;
using Pelihuone.Application.Events;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Peru tapahtuma -use casen testit: säännöt 13 ja 20 (spec 002 kriteerit 21–24).
/// </summary>
public sealed class CancelRoomEventTests
{
    private readonly TestWorld _world = new();

    /// <summary>Peruttu tapahtuma ei enää estä varauksia, mutta sen perumat varaukset pysyvät perutuina.</summary>
    [Fact]
    public async Task Peru_EnnenAlkua_VapauttaaAjanMuttaEiPalautaVarauksia()
    {
        // spec 002 kriteerit 21 ja 22
        await _world.As(_world.User123).Book("PC-4", Time.Tuesday(13), Time.Tuesday(14));
        Guid id = (await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16))).Value.RoomEvent.Id;

        Result<Guid> cancelled = await Cancel(_world.Admin900, id);
        Result<BookingView> rebooked = await _world.As(_world.User456).Book("PC-4", Time.Tuesday(13), Time.Tuesday(14));

        Assert.True(cancelled.IsSuccess);
        Assert.True(rebooked.IsSuccess);
        Assert.Equal(BookingStatus.Cancelled, _world.Database.Bookings.Single(b => b.UserId == _world.User123).Status);
    }

    /// <summary>Alkanutta tapahtumaa ei voi perua.</summary>
    [Fact]
    public async Task Peru_Alkanut_HylkaaJoAlkanut()
    {
        // spec 002 kriteeri 23
        Guid id = (await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16))).Value.RoomEvent.Id;
        _world.Clock.Set(Time.Tuesday(13, 30));

        Assert.Equal(RuleCodes.AlreadyStarted, (await Cancel(_world.Admin900, id)).Violation.Code);
    }

    /// <summary>Opiskelija ei peru tapahtumaa.</summary>
    [Fact]
    public async Task Peru_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 002 kriteeri 24
        Guid id = (await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16))).Value.RoomEvent.Id;

        Assert.Equal(RuleCodes.Forbidden, (await Cancel(_world.User123, id)).Violation.Code);
    }

    /// <summary>Tuntematon tapahtuma hylätään.</summary>
    [Fact]
    public async Task Peru_Tuntematon_HylkaaEiLoydy()
    {
        Assert.Equal(RuleCodes.NotFound, (await Cancel(_world.Admin900, Guid.NewGuid())).Violation.Code);
    }

    private Task<Result<Guid>> Cancel(Guid userId, Guid roomEventId) =>
        _world.As(userId).CancelRoomEvent.Execute(new CancelRoomEventCommand(roomEventId), CancellationToken.None);
}
