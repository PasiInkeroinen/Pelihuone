using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Aikavälin testit: sääntö 1 ja puoliavoimuus.
/// </summary>
public sealed class TimeSlotTests
{
    /// <summary>Alku 10.10 ei osu 15 minuutin rajalle.</summary>
    [Fact]
    public void Luo_AlkuEiAikayksikonRajalla_HylkaaVirheellinenAikavali()
    {
        // spec 001 kriteeri 7
        Result<TimeSlot> slot = Fixture.Slot(Fixture.Monday(10, 10), Fixture.Monday(11, 10));

        Assert.True(slot.IsFailure);
        Assert.Equal(RuleCodes.InvalidTimeSlot, slot.Violation.Code);
    }

    /// <summary>Loppu ennen alkua hylätään.</summary>
    [Fact]
    public void Luo_LoppuEnnenAlkua_HylkaaVirheellinenAikavali()
    {
        // spec 001 kriteeri 8
        Result<TimeSlot> slot = Fixture.Slot(Fixture.Monday(11), Fixture.Monday(10));

        Assert.Equal(RuleCodes.InvalidTimeSlot, slot.Violation.Code);
    }

    /// <summary>Tyhjä väli hylätään.</summary>
    [Fact]
    public void Luo_AlkuSamaKuinLoppu_HylkaaVirheellinenAikavali()
    {
        // spec 001 kriteeri 9
        Result<TimeSlot> slot = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(10));

        Assert.Equal(RuleCodes.InvalidTimeSlot, slot.Violation.Code);
    }

    /// <summary>Kelvollinen väli tallentuu UTC:nä.</summary>
    [Fact]
    public void Luo_ValiAikayksikonRajoilla_TallentaaUtcHetket()
    {
        // spec 001 kriteeri 1
        TimeSlot slot = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(11)).Value;

        Assert.Equal(new DateTimeOffset(2027, 1, 11, 8, 0, 0, TimeSpan.Zero), slot.Start);
        Assert.Equal(TimeSpan.Zero, slot.Start.Offset);
        Assert.Equal(TimeSpan.FromHours(1), slot.Duration);
    }

    /// <summary>10.00–11.00 ja 11.00–12.00 eivät ole päällekkäin, koska loppuhetki ei kuulu väliin.</summary>
    [Fact]
    public void Paallekkain_PerakkaisetValit_EiPaallekkain()
    {
        // spec 001 kriteerit 3 ja 4
        TimeSlot first = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(11)).Value;
        TimeSlot next = Fixture.Slot(Fixture.Monday(11), Fixture.Monday(12)).Value;
        TimeSlot previous = Fixture.Slot(Fixture.Monday(9), Fixture.Monday(10)).Value;

        Assert.False(first.Overlaps(next));
        Assert.False(first.Overlaps(previous));
    }

    /// <summary>Osittain ja kokonaan päällekkäiset välit ovat päällekkäin.</summary>
    [Fact]
    public void Paallekkain_OsittainTaiKattava_Paallekkain()
    {
        // spec 001 kriteerit 2 ja 5
        TimeSlot booked = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(11)).Value;
        TimeSlot partial = Fixture.Slot(Fixture.Monday(10, 30), Fixture.Monday(11, 30)).Value;
        TimeSlot covering = Fixture.Slot(Fixture.Monday(9), Fixture.Monday(12)).Value;

        Assert.True(booked.Overlaps(partial));
        Assert.True(booked.Overlaps(covering));
        Assert.True(covering.Overlaps(booked));
    }

    /// <summary>Loppuhetki ei kuulu väliin.</summary>
    [Fact]
    public void SisaltaaHetken_Loppuhetki_EiSisalla()
    {
        TimeSlot slot = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(11)).Value;

        Assert.True(slot.Contains(Fixture.Monday(10)));
        Assert.False(slot.Contains(Fixture.Monday(11)));
    }
}
