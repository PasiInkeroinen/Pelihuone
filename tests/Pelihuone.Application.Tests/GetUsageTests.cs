using Pelihuone.Application.Bookings;
using Pelihuone.Application.Statistics;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Laske käyttöaste -use casen testit: sääntö 29 (spec 012).
/// </summary>
public sealed class GetUsageTests
{
    private static readonly DateOnly _monday = new(2027, 1, 11);
    private static readonly DateOnly _friday = new(2027, 1, 15);
    private readonly TestWorld _world = new();

    /// <summary>Pisteen käyttöaste on varattu aika jaettuna jakson aukioloajalla; suljettu päivä ei kasvata aukioloa.</summary>
    [Fact]
    public async Task Laske_VarausMaanantaina_PisteenJaPaivanProsentit()
    {
        // spec 012 kriteerit 2 ja 3
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(12));

        UsageView usage = (await Usage(_world.Admin900, _monday, _friday)).Value;

        StationUsage pc4 = usage.Stations.Single(s => s.StationCode == "PC-4");
        Assert.Equal(TimeSpan.FromMinutes(120), pc4.Booked);
        Assert.Equal(TimeSpan.FromMinutes(2160), pc4.Open);
        Assert.Equal(5.6m, pc4.Percent);
        DayUsage friday = usage.Days.Single(d => d.Day == _friday);
        Assert.Equal(TimeSpan.Zero, friday.Open);
        Assert.Null(friday.Percent);
        Assert.Equal(2.8m, usage.Days.Single(d => d.Day == _monday).Percent);
    }

    /// <summary>Peruttu ei ole varattua aikaa, mutta lasketaan syittäin; tapahtuma näkyy erikseen.</summary>
    [Fact]
    public async Task Laske_PeruttuJaTapahtuma_Erikseen()
    {
        // spec 012 kriteerit 4 ja 5
        Guid cancelled = (await _world.As(_world.User456).Book("PC-5", Time.Tuesday(10), Time.Tuesday(11))).Value.Id;
        await _world.As(_world.User456).CancelBooking.Execute(new CancelBookingCommand(cancelled), CancellationToken.None);
        await _world.As(_world.Admin900).Organize(Time.Local(2027, 1, 13, 13), Time.Local(2027, 1, 13, 16));

        UsageView usage = (await Usage(_world.Admin900, _monday, _friday)).Value;

        Assert.All(usage.Stations, s => Assert.Equal(TimeSpan.Zero, s.Booked));
        Assert.Equal(1, usage.Cancelled[CancellationReason.Booker]);
        Assert.Equal(0, usage.Bookings);
        Assert.Equal(TimeSpan.FromMinutes(180), usage.RoomEvents);
    }

    /// <summary>Liian pitkä tai väärin päin oleva jakso hylätään; raja on asetus.</summary>
    [Fact]
    public async Task Laske_JaksoYliRajan_HylkaaVirheellinenAikavali()
    {
        // spec 012 kriteerit 7 ja 9
        Assert.Equal(RuleCodes.InvalidTimeSlot, (await Usage(_world.Admin900, _monday, _monday.AddDays(92))).Violation.Code);
        Assert.Equal(RuleCodes.InvalidTimeSlot, (await Usage(_world.Admin900, _friday, _monday)).Violation.Code);

        _world.Settings.UsagePeriodMaxDays = 7;
        Assert.Equal(RuleCodes.InvalidTimeSlot, (await Usage(_world.Admin900, _monday, _monday.AddDays(7))).Violation.Code);
        Assert.True((await Usage(_world.Admin900, _monday, _monday.AddDays(6))).IsSuccess);
    }

    /// <summary>Opiskelija ei näe käyttöastetta.</summary>
    [Fact]
    public async Task Laske_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 012 kriteeri 8
        Assert.Equal(RuleCodes.Forbidden, (await Usage(_world.User123, _monday, _friday)).Violation.Code);
    }

    private Task<Result<UsageView>> Usage(Guid userId, DateOnly from, DateOnly to) =>
        _world.As(userId).GetUsage.Execute(new GetUsageQuery(from, to), CancellationToken.None);
}
