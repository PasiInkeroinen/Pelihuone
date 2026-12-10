using Pelihuone.Application.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Pidennä varaus -use casen testit: säännöt 3, 12 ja 16 (spec 004).
/// </summary>
public sealed class ExtendBookingTests
{
    private readonly TestWorld _world = new();

    /// <summary>Pidennys onnistuu, ja oman vanhan välin aika ei lasketa kiintiöön kahdesti.</summary>
    [Fact]
    public async Task Pidenna_EnnenAlkua_KiintioLasketaanKerran()
    {
        // spec 004 kriteeri 8
        Guid id = await BookAsync(10, 12);

        Result<BookingView> extended = await Extend(id, Time.Monday(14));

        Assert.Equal(Time.Monday(14), extended.Value.End);
    }

    /// <summary>Pidennys yli päiväkiintiön hylätään.</summary>
    [Fact]
    public async Task Pidenna_YliKiintion_HylkaaPaivakiintioTaynna()
    {
        // spec 004 kriteeri 10
        Guid id = await BookAsync(10, 11);
        await _world.As(_world.User123).Book("PC-1", Time.Monday(12), Time.Monday(15));

        Assert.Equal(RuleCodes.DailyQuotaFull, (await Extend(id, Time.Monday(12))).Violation.Code);
    }

    /// <summary>Alkanutta ei pidennetä (tilaus X17).</summary>
    [Fact]
    public async Task Pidenna_Alkanut_HylkaaJoAlkanut()
    {
        // spec 004 kriteeri 11
        Guid id = await BookAsync(10, 11);
        _world.Clock.Set(Time.Monday(10, 15));

        Assert.Equal(RuleCodes.AlreadyStarted, (await Extend(id, Time.Monday(12))).Violation.Code);
    }

    private async Task<Guid> BookAsync(int startHour, int endHour) =>
        (await _world.As(_world.User123).Book("PC-4", Time.Monday(startHour), Time.Monday(endHour))).Value.Id;

    private Task<Result<BookingView>> Extend(Guid bookingId, DateTimeOffset newEnd) =>
        _world.As(_world.User123).ExtendBooking.Execute(new ExtendBookingCommand(bookingId, newEnd), CancellationToken.None);
}
