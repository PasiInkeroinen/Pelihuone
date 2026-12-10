using Pelihuone.Application.Availability;
using Pelihuone.Application.Bookings;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Varaa pelipiste -use casen testit: säännöt 14–17, 19, 20 ja 24 sekä rinnakkaisuus ja asetusten vaihto (spec 001).
/// </summary>
public sealed class BookStationTests
{
    private readonly TestWorld _world = new();

    /// <summary>Kelvollinen varaus tallentuu yhdellä tallennuksella ja palauttaa varaajan näyttönimen.</summary>
    [Fact]
    public async Task Varaa_KaikkiSaannotLapi_TallentuuYhdellaTallennuksella()
    {
        // spec 001 kriteeri 1
        TestScope scope = _world.As(_world.User123);

        Result<BookingView> booking = await scope.Book("PC-4", Time.Monday(10), Time.Monday(11));

        Assert.True(booking.IsSuccess);
        Assert.Equal("PC-4", booking.Value.StationCode);
        Assert.Equal(BookingState.Active, booking.Value.State);
        Assert.Equal("Pelaaja 123", booking.Value.DisplayName);
        Assert.Equal(1, scope.UnitOfWork.CommitCount);
        Assert.Single(_world.Database.Bookings);
    }

    /// <summary>Osittain tai kokonaan päällekkäinen varaus samalle pisteelle hylätään.</summary>
    /// <param name="startHour">Alun tunti.</param>
    /// <param name="startMinute">Alun minuutti.</param>
    /// <param name="endHour">Lopun tunti.</param>
    /// <param name="endMinute">Lopun minuutti.</param>
    [Theory]
    [InlineData(10, 30, 11, 30)] // spec 001 kriteeri 2
    [InlineData(9, 0, 12, 0)] // spec 001 kriteeri 5
    public async Task Varaa_PaallekkainenVali_HylkaaPaallekkainenVaraus(int startHour, int startMinute, int endHour, int endMinute)
    {
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));
        TestScope scope = _world.As(_world.User456);

        Result<BookingView> second = await scope.Book("PC-4", Time.Monday(startHour, startMinute), Time.Monday(endHour, endMinute));

        Assert.Equal(RuleCodes.OverlappingBooking, second.Violation.Code);
        Assert.Equal("PC-4", second.Violation.Details["pelipiste"]);
        Assert.Equal(0, scope.UnitOfWork.CommitCount);
        Assert.Single(_world.Database.Bookings);
    }

    /// <summary>Peräkkäiset varaukset ja varaus eri pisteelle onnistuvat.</summary>
    [Fact]
    public async Task Varaa_PerakkainTaiEriPiste_Onnistuu()
    {
        // spec 001 kriteerit 3, 4 ja 6
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));

        Assert.True((await _world.As(_world.User456).Book("PC-4", Time.Monday(11), Time.Monday(12))).IsSuccess);
        Assert.True((await _world.As(_world.User456).Book("PC-4", Time.Monday(9), Time.Monday(10))).IsSuccess);
        Assert.True((await _world.As(_world.User456).Book("PC-5", Time.Monday(10), Time.Monday(11))).IsSuccess);
    }

    /// <summary>Peruttu varaus ei estä uutta varausta samalle ajalle.</summary>
    [Fact]
    public async Task Varaa_PeruttuVarausSamallaAjalla_Onnistuu()
    {
        Result<BookingView> first = await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));
        await _world.As(_world.User123).CancelBooking.Execute(new CancelBookingCommand(first.Value.Id), CancellationToken.None);

        Assert.True((await _world.As(_world.User456).Book("PC-4", Time.Monday(10), Time.Monday(11))).IsSuccess);
    }

    /// <summary>Tuntematon piste hylätään.</summary>
    [Fact]
    public async Task Varaa_TuntematonPiste_HylkaaEiLoydy()
    {
        // spec 001 kriteeri 25
        Result<BookingView> booking = await _world.As(_world.User123).Book("PC-9", Time.Monday(10), Time.Monday(11));

        Assert.Equal(RuleCodes.NotFound, booking.Violation.Code);
    }

    /// <summary>Säännöt 1–7 tulevat Domainista samoilla tunnuksilla.</summary>
    [Fact]
    public async Task Varaa_SuljettuAika_HylkaaSuljettu()
    {
        // spec 001 kriteeri 10
        Result<BookingView> booking = await _world.As(_world.User123).Book("PC-4", Time.Monday(6, 45), Time.Monday(7, 45));

        Assert.Equal(RuleCodes.Closed, booking.Violation.Code);
    }

    /// <summary>PS5 ja TV-tilan Switch eivät ole varattuina samaan aikaan, kumpaankaan suuntaan.</summary>
    [Fact]
    public async Task Varaa_Ps5JaSwitchTvPaallekkain_HylkaaTvVarattu()
    {
        // spec 001 kriteerit 28 ja 31
        await _world.As(_world.User123).Book("PS5", Time.Monday(10), Time.Monday(11));
        Result<BookingView> switchTv = await _world.As(_world.User456).Book("SWITCH", Time.Monday(10, 30), Time.Monday(11, 30), SwitchMode.Tv);

        TestWorld other = new();
        await other.As(other.User456).Book("SWITCH", Time.Monday(10), Time.Monday(11), SwitchMode.Tv);
        Result<BookingView> ps5 = await other.As(other.User123).Book("PS5", Time.Monday(10, 30), Time.Monday(11, 30));

        Assert.Equal(RuleCodes.TvTaken, switchTv.Violation.Code);
        Assert.Equal(RuleCodes.TvTaken, ps5.Violation.Code);
    }

    /// <summary>Switch käsikonsolina ei käytä TV:tä, ja TV-varaus heti PS5:n perään onnistuu.</summary>
    [Fact]
    public async Task Varaa_SwitchKasikonsoliTaiPerakkain_Onnistuu()
    {
        // spec 001 kriteerit 29 ja 30
        await _world.As(_world.User123).Book("PS5", Time.Monday(10), Time.Monday(11));

        Result<BookingView> handheld = await _world.As(_world.User456).Book("SWITCH", Time.Monday(10, 30), Time.Monday(11, 30), SwitchMode.Handheld);
        Result<BookingView> tvAfter = await _world.As(_world.Admin900).Book("SWITCH", Time.Monday(11, 30), Time.Monday(12), SwitchMode.Tv);

        Assert.True(handheld.IsSuccess);
        Assert.True(tvAfter.IsSuccess);
    }

    /// <summary>Tapahtuman ajalle ei voi varata, mutta sitä ennen voi.</summary>
    [Fact]
    public async Task Varaa_TapahtumanAikana_HylkaaTapahtumaKaynnissa()
    {
        // spec 001 kriteerit 32 ja 33
        await _world.As(_world.Admin900).Organize(Time.Monday(13), Time.Monday(16));

        Result<BookingView> during = await _world.As(_world.User123).Book("PC-4", Time.Monday(12, 30), Time.Monday(13, 30));
        Result<BookingView> before = await _world.As(_world.User123).Book("PC-4", Time.Monday(12), Time.Monday(13));

        Assert.Equal(RuleCodes.RoomEventInProgress, during.Violation.Code);
        Assert.Equal("Turnaus", during.Violation.Details["tapahtuma"]);
        Assert.True(before.IsSuccess);
    }

    /// <summary>Viides tunti samalle päivälle hylätään, ja vastaus kertoo käytetyn ajan.</summary>
    [Fact]
    public async Task Varaa_PaivakiintioTaynna_HylkaaPaivakiintioTaynna()
    {
        // spec 001 kriteeri 34
        await _world.As(_world.User123).Book("PC-1", Time.Monday(8), Time.Monday(10));
        await _world.As(_world.User123).Book("PC-2", Time.Monday(10), Time.Monday(12));

        Result<BookingView> fifth = await _world.As(_world.User123).Book("PC-3", Time.Monday(12), Time.Monday(12, 30));

        Assert.Equal(RuleCodes.DailyQuotaFull, fifth.Violation.Code);
        Assert.Equal("240", fifth.Violation.Details["kaytetty"]);
        Assert.Equal("240", fifth.Violation.Details["kiintio"]);
    }

    /// <summary>Kaksi päällekkäistä varausta eri pisteille kuluttaa yhteisen ajan kerran.</summary>
    [Fact]
    public async Task Varaa_PaallekkaisetEriPisteille_KuluttaaUnionin()
    {
        // spec 001 kriteerit 35 ja 36
        await _world.As(_world.User123).Book("PC-1", Time.Monday(10), Time.Monday(12));
        await _world.As(_world.User123).Book("PC-2", Time.Monday(11), Time.Monday(13));

        Result<UsedTimeView> used = await _world.As(_world.User123).GetUsedTime.Execute(new GetUsedTimeQuery(new DateOnly(2027, 1, 11)), CancellationToken.None);
        Result<BookingView> fourthHour = await _world.As(_world.User123).Book("PC-3", Time.Monday(13), Time.Monday(14));
        Result<BookingView> beyond = await _world.As(_world.User123).Book("PC-3", Time.Monday(14), Time.Monday(14, 30));

        Assert.Equal(TimeSpan.FromMinutes(180), used.Value.Used);
        Assert.Equal(TimeSpan.FromMinutes(60), used.Value.Remaining);
        Assert.True(fourthHour.IsSuccess);
        Assert.Equal(RuleCodes.DailyQuotaFull, beyond.Violation.Code);
    }

    /// <summary>Perutun varauksen aika palautuu kiintiöön, ja kiintiö on päiväkohtainen.</summary>
    [Fact]
    public async Task Varaa_PeruttuTaiSeuraavaPaiva_KiintioRiittaa()
    {
        // spec 001 kriteerit 37 ja 38
        await _world.As(_world.User123).Book("PC-1", Time.Monday(8), Time.Monday(10));
        Result<BookingView> second = await _world.As(_world.User123).Book("PC-2", Time.Monday(10), Time.Monday(12));

        Result<BookingView> nextDay = await _world.As(_world.User123).Book("PC-3", Time.Tuesday(10), Time.Tuesday(12));
        await _world.As(_world.User123).CancelBooking.Execute(new CancelBookingCommand(second.Value.Id), CancellationToken.None);
        Result<BookingView> afterCancel = await _world.As(_world.User123).Book("PC-3", Time.Monday(12), Time.Monday(12, 30));

        Assert.True(nextDay.IsSuccess);
        Assert.True(afterCancel.IsSuccess);
    }

    /// <summary>Estetty ei varaa eston aikana; eston päätyttyä varaus onnistuu ilman ajastinta.</summary>
    [Fact]
    public async Task Varaa_Estetty_HylkaaKayttajaEstettyKunnesEstoPaattyy()
    {
        // spec 001 kriteerit 39 ja 40
        _world.Database.Suspensions.Add(Suspension.Create(_world.User456, Time.Monday(0), Time.Local(2027, 1, 13, 0), "Myöhästely", _world.Admin900, _world.Clock.Now()).Value);

        Result<BookingView> during = await _world.As(_world.User456).Book("PC-4", Time.Monday(10), Time.Monday(11));
        _world.Clock.Set(Time.Local(2027, 1, 13, 8));
        Result<BookingView> after = await _world.As(_world.User456).Book("PC-4", Time.Local(2027, 1, 13, 10), Time.Local(2027, 1, 13, 11));

        Assert.Equal(RuleCodes.UserSuspended, during.Violation.Code);
        Assert.True(after.IsSuccess);
    }

    /// <summary>Tulevan eston ajalle ei voi varata etukäteen.</summary>
    [Fact]
    public async Task Varaa_TulevanEstonAjalle_HylkaaKayttajaEstetty()
    {
        _world.Database.Suspensions.Add(Suspension.Create(_world.User456, Time.Tuesday(0), Time.Local(2027, 1, 13, 0), null, _world.Admin900, _world.Clock.Now()).Value);

        Result<BookingView> booking = await _world.As(_world.User456).Book("PC-4", Time.Tuesday(10), Time.Tuesday(11));

        Assert.Equal(RuleCodes.UserSuspended, booking.Violation.Code);
    }

    /// <summary>Vierailija ei varaa.</summary>
    [Fact]
    public async Task Varaa_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        // spec 001 kriteeri 41
        Result<BookingView> booking = await _world.Visitor.Book("PC-4", Time.Monday(10), Time.Monday(11));

        Assert.Equal(RuleCodes.AuthenticationRequired, booking.Violation.Code);
    }

    /// <summary>
    /// Rinnakkaisuus: kaksi samanaikaista pyyntöä samalle pisteelle ja välille samasta lähtötilasta tuottaa yhden varauksen.
    /// </summary>
    [Fact]
    public async Task Varaa_KaksiPyyntoaYhtaAikaa_YksiVaraus()
    {
        // spec 001 kriteeri 42, Tehtävät 6; ADR 0002
        TestScope first = _world.As(_world.User123);
        TestScope second = _world.As(_world.User456);

        Result<BookingView>[] results = await Task.WhenAll(
            Task.Run(() => first.Book("PC-4", Time.Monday(10), Time.Monday(11))),
            Task.Run(() => second.Book("PC-4", Time.Monday(10), Time.Monday(11))));

        Assert.Single(results, r => r.IsSuccess);
        Assert.Single(results, r => r.IsFailure && r.Violation.Code == RuleCodes.OverlappingBooking);
        Assert.Single(_world.Database.Bookings);
    }

    /// <summary>Ilman näyttönimeä ei voi varata.</summary>
    [Fact]
    public async Task Varaa_IlmanNayttonimea_HylkaaNayttonimiPuuttuu()
    {
        // spec 001 kriteeri 44
        Guid nameless = _world.AddUser("nimeton@example.test", Role.Student, null, acceptGuidelines: true);

        Result<BookingView> booking = await _world.As(nameless).Book("PC-4", Time.Monday(10), Time.Monday(11));

        Assert.Equal(RuleCodes.DisplayNameMissing, booking.Violation.Code);
    }

    /// <summary>Hyväksymättömillä säännöillä ei voi varata.</summary>
    [Fact]
    public async Task Varaa_SaannotHyvaksymatta_HylkaaSaannotHyvaksymatta()
    {
        // spec 001 kriteeri 45
        Guid newcomer = _world.AddUser("uusi@example.test", Role.Student, "Uusi", acceptGuidelines: false);

        Result<BookingView> booking = await _world.As(newcomer).Book("PC-4", Time.Monday(10), Time.Monday(11));

        Assert.Equal(RuleCodes.GuidelinesNotAccepted, booking.Violation.Code);
    }

    /// <summary>Admin noudattaa samoja sääntöjä, myös päiväkiintiötä.</summary>
    [Fact]
    public async Task Varaa_Admin_SamatSaannot()
    {
        // spec 001 kriteeri 47
        Result<BookingView> booking = await _world.As(_world.Admin900).Book("PC-4", Time.Monday(10), Time.Monday(14));
        Result<BookingView> overQuota = await _world.As(_world.Admin900).Book("PC-5", Time.Monday(14), Time.Monday(15));

        Assert.True(booking.IsSuccess);
        Assert.Equal(RuleCodes.DailyQuotaFull, overQuota.Violation.Code);
    }

    /// <summary>
    /// Asetustesti: sama pyyntö onnistuu asetuksilla A ja hylätään asetuksilla B ilman koodimuutosta; vanha varaus ei muutu.
    /// </summary>
    [Fact]
    public async Task Varaa_AsetuksetVaihtuvat_SamaPyyntoHylataan()
    {
        // kielto 9; arkkitehtuuri.md, Valmis
        Result<BookingView> withA = await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(13));

        _world.Database.Room.ChangePolicy(TestWorld.Policy(maximumHours: 2));
        Result<BookingView> withB = await _world.As(_world.User456).Book("PC-5", Time.Monday(10), Time.Monday(13));

        Assert.True(withA.IsSuccess);
        Assert.Equal(RuleCodes.TooLong, withB.Violation.Code);
        Assert.Equal(TimeSpan.FromHours(3), _world.Database.Bookings.Single().Slot.Duration);
    }

    /// <summary>Sääntö 16: etuajassa lopetettu varaus kuluttaa kiintiötä vain alusta uuteen loppuunsa.</summary>
    [Fact]
    public async Task Varaa_LopetettuVaraus_KuluttaaAlustaLopetukseen()
    {
        // spec 003 kriteeri 4
        Guid full = (await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(14))).Value.Id;
        _world.Clock.Set(Time.Monday(10, 20));
        Result<BookingView> beforeEnd = await _world.As(_world.User123).Book("PC-5", Time.Monday(12), Time.Monday(15, 30));

        await _world.As(_world.User123).EndBookingEarly.Execute(new EndBookingEarlyCommand(full), CancellationToken.None);
        Result<BookingView> afterEnd = await _world.As(_world.User123).Book("PC-5", Time.Monday(12), Time.Monday(15, 30));

        Assert.Equal(RuleCodes.DailyQuotaFull, beforeEnd.Violation.Code);
        Assert.True(afterEnd.IsSuccess);
    }
}
