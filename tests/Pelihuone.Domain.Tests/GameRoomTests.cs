using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Pelihuoneen testit: sääntö 2 (aukioloaika, viikonloppu, poikkeuspäivä) ja paikallinen päivä.
/// </summary>
public sealed class GameRoomTests
{
    /// <summary>Varaus, joka alkaa ennen avausta, hylätään.</summary>
    [Fact]
    public void OnkoAuki_AlkaaEnnenAvausta_HylkaaSuljettu()
    {
        // spec 001 kriteeri 10
        Result open = Fixture.Room().IsOpen(Fixture.Slot(Fixture.Monday(6, 45), Fixture.Monday(7, 45)).Value);

        Assert.Equal(RuleCodes.Closed, open.Violation.Code);
    }

    /// <summary>Varaus, joka päättyy sulkemisen jälkeen, hylätään.</summary>
    [Fact]
    public void OnkoAuki_PaattyySulkemisenJalkeen_HylkaaSuljettu()
    {
        // spec 001 kriteeri 11, spec 002 kriteeri 8
        Result open = Fixture.Room().IsOpen(Fixture.Slot(Fixture.Monday(15, 30), Fixture.Monday(16, 30)).Value);

        Assert.Equal(RuleCodes.Closed, open.Violation.Code);
    }

    /// <summary>Varaus saa päättyä sulkemishetkellä.</summary>
    [Fact]
    public void OnkoAuki_PaattyySulkemishetkella_Onnistuu()
    {
        // spec 001 kriteeri 12
        Result open = Fixture.Room().IsOpen(Fixture.Slot(Fixture.Monday(15), Fixture.Monday(16)).Value);

        Assert.True(open.IsSuccess);
    }

    /// <summary>Lauantaina tila on suljettu.</summary>
    [Fact]
    public void OnkoAuki_Lauantai_HylkaaSuljettu()
    {
        // spec 001 kriteeri 13, spec 002 kriteeri 9
        Result open = Fixture.Room().IsOpen(Fixture.Slot(Fixture.Local(2027, 1, 16, 10), Fixture.Local(2027, 1, 16, 11)).Value);

        Assert.Equal(RuleCodes.Closed, open.Violation.Code);
    }

    /// <summary>Suljettuna poikkeuspäivänä ei voi varata.</summary>
    [Fact]
    public void OnkoAuki_SuljettuPoikkeuspaiva_HylkaaSuljettu()
    {
        // spec 001 kriteeri 14
        Result open = Fixture.Room().IsOpen(Fixture.Slot(Fixture.Local(2027, 1, 15, 10), Fixture.Local(2027, 1, 15, 11)).Value);

        Assert.Equal(RuleCodes.Closed, open.Violation.Code);
    }

    /// <summary>Poikkeava aukioloaika ohittaa viikonpäivän ajan.</summary>
    [Fact]
    public void OnkoAuki_PoikkeavaAika_NoudattaaPoikkeusta()
    {
        GameRoom room = Fixture.Room();
        room.SetOpeningException(OpeningException.Create(new DateOnly(2027, 1, 12), new TimeOnly(9, 0), new TimeOnly(12, 0)).Value);

        Assert.True(room.IsOpen(Fixture.Slot(Fixture.Local(2027, 1, 12, 9), Fixture.Local(2027, 1, 12, 12)).Value).IsSuccess);
        Assert.True(room.IsOpen(Fixture.Slot(Fixture.Local(2027, 1, 12, 12), Fixture.Local(2027, 1, 12, 13)).Value).IsFailure);
    }

    /// <summary>Kesäajan alettua klo 7.00 on yhä avausaika, vaikka UTC-hetki siirtyy tunnilla.</summary>
    [Fact]
    public void OnkoAuki_KesaajanJalkeenKlo7_Onnistuu()
    {
        // spec 001 kriteeri 15
        TimeSlot slot = Fixture.Slot(Fixture.Local(2027, 3, 29, 7), Fixture.Local(2027, 3, 29, 8)).Value;

        Assert.Equal(new DateTimeOffset(2027, 3, 29, 4, 0, 0, TimeSpan.Zero), slot.Start);
        Assert.True(Fixture.Room().IsOpen(slot).IsSuccess);
    }

    /// <summary>Kesäajan vaihtopäivä on 23 tuntia pitkä; päiväkiintiö lasketaan paikallisesta päivästä.</summary>
    [Fact]
    public void PaivanRajat_KesaajanVaihtopaiva_23Tuntia()
    {
        (DateTimeOffset start, DateTimeOffset end) = Fixture.Room().DayBounds(new DateOnly(2027, 3, 28));

        Assert.Equal(TimeSpan.FromHours(23), end - start);
    }

    /// <summary>Hetken paikallinen päivä lasketaan pelihuoneen aikavyöhykkeessä.</summary>
    [Fact]
    public void PaikallinenPaiva_UtcIlta_SeuraavaPaiva()
    {
        DateOnly day = Fixture.Room().LocalDate(new DateTimeOffset(2027, 1, 11, 22, 30, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2027, 1, 12), day);
    }

    /// <summary>Tuntematon aikavyöhyke hylätään.</summary>
    [Fact]
    public void Luo_TuntematonAikavyohyke_HylkaaVirheellisetAsetukset()
    {
        Result<GameRoom> room = GameRoom.Create("Pelihuone", "Mars/Olympus", Fixture.Room().OpeningHours, Fixture.Policy());

        Assert.Equal(RuleCodes.InvalidSettings, room.Violation.Code);
    }

    /// <summary>Aukioloaika, jossa avaus on sulkemisen jälkeen, hylätään.</summary>
    [Fact]
    public void Aukioloajat_AvausSulkemisenJalkeen_HylkaaVirheellisetAsetukset()
    {
        // spec 008 kriteeri 3
        Result<OpeningHours> hours = OpeningHours.Create(new Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)>
        {
            [DayOfWeek.Monday] = (new TimeOnly(16, 0), new TimeOnly(7, 0)),
        });

        Assert.Equal(RuleCodes.InvalidSettings, hours.Violation.Code);
        Assert.Equal("maanantai", hours.Violation.Details["viikonpaiva"]);
    }

    /// <summary>Asetusten muutos koskee vain uusia varauksia; vanha varaus pysyy ennallaan.</summary>
    [Fact]
    public void VaihdaAsetukset_EnimmaiskestoLyhenee_VanhaVarausEnnallaan()
    {
        // spec 008 kriteeri 10
        GameRoom room = Fixture.Room();
        TimeSlot threeHours = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(13)).Value;
        Booking booking = Booking.Create(Fixture.User123, Fixture.Station(), threeHours, null, room, Fixture.Now).Value;

        room.ChangePolicy(Fixture.Policy(maximumHours: 2));

        Assert.Equal(threeHours, booking.Slot);
        Assert.True(booking.IsActive(Fixture.Now));
        Assert.Equal(RuleCodes.TooLong, room.Policy.CheckDuration(threeHours).Violation.Code);
    }
}
