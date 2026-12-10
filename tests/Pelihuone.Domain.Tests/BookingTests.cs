using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Varauksen testit: säännöt 2–4, 6–9, 11 ja 12, laskettu tila ja sallitut toiminnot (ADR 0010).
/// </summary>
public sealed class BookingTests
{
    /// <summary>Kelvollinen varaus on voimassa ja kiinnittää pisteen.</summary>
    [Fact]
    public void Luo_KaikkiSaannotLapi_Voimassa()
    {
        // spec 001 kriteeri 1
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Assert.Equal("PC-4", booking.StationCode);
        Assert.Equal(Fixture.User123, booking.UserId);
        Assert.Equal(BookingStatus.Active, booking.Status);
        Assert.Equal(BookingState.Active, booking.StatusAt(Fixture.Now));
        Assert.False(booking.UsesSharedTv);
    }

    /// <summary>Kesto: 15 min hylätään, 30 min ja 4 h onnistuvat, 4 h 15 min hylätään.</summary>
    /// <param name="endHour">Lopun tunti.</param>
    /// <param name="endMinute">Lopun minuutti.</param>
    /// <param name="expectedCode">Odotettu sääntövirhe tai <c>null</c>.</param>
    [Theory]
    [InlineData(10, 15, RuleCodes.TooShort)] // spec 001 kriteeri 16
    [InlineData(10, 30, null)] // spec 001 kriteeri 17
    [InlineData(14, 0, null)] // spec 001 kriteeri 18
    [InlineData(14, 15, RuleCodes.TooLong)] // spec 001 kriteeri 19
    public void Luo_Kesto_NoudattaaVahimmaisJaEnimmaiskestoa(int endHour, int endMinute, string? expectedCode)
    {
        Result<Booking> booking = Create(Fixture.Monday(10), Fixture.Monday(endHour, endMinute), Fixture.Now);

        Assert.Equal(expectedCode, booking.IsFailure ? booking.Violation.Code : null);
    }

    /// <summary>Mennyttä aikaa ei voi varata.</summary>
    [Fact]
    public void Luo_AlkuEnnenNyt_HylkaaMenneisyydessa()
    {
        // spec 001 kriteeri 20
        Result<Booking> booking = Create(Fixture.Monday(8), Fixture.Monday(9), Fixture.Monday(8, 15));

        Assert.Equal(RuleCodes.InThePast, booking.Violation.Code);
    }

    /// <summary>Varauksen voi aloittaa heti aikayksikön rajalta.</summary>
    [Fact]
    public void Luo_AlkuNytAikayksikonRajalla_Onnistuu()
    {
        // spec 001 kriteeri 21
        Result<Booking> booking = Create(Fixture.Monday(8, 15), Fixture.Monday(9, 15), Fixture.Monday(8, 15));

        Assert.True(booking.IsSuccess);
    }

    /// <summary>56 päivän päähän voi varata, 64 päivän päähän ei.</summary>
    [Fact]
    public void Luo_Varaushorisontti_HylkaaLiianKaukana()
    {
        // spec 001 kriteerit 22 ja 23
        Result<Booking> within = Create(Fixture.Local(2027, 3, 8, 10), Fixture.Local(2027, 3, 8, 11), Fixture.Now);
        Result<Booking> beyond = Create(Fixture.Local(2027, 3, 16, 10), Fixture.Local(2027, 3, 16, 11), Fixture.Now);

        Assert.True(within.IsSuccess);
        Assert.Equal(RuleCodes.TooFarAhead, beyond.Violation.Code);
    }

    /// <summary>Huollossa olevaa pistettä ei voi varata.</summary>
    [Fact]
    public void Luo_HuollossaOlevaPiste_HylkaaPisteEiKaytossa()
    {
        // spec 001 kriteeri 24
        GamingStation station = Fixture.Station();
        station.SetStatus(StationStatus.Maintenance);

        Result<Booking> booking = Booking.Create(Fixture.User123, station, Fixture.Slot(Fixture.Monday(10), Fixture.Monday(11)).Value, null, Fixture.Room(), Fixture.Now);

        Assert.Equal(RuleCodes.StationNotInUse, booking.Violation.Code);
    }

    /// <summary>Säännöt tarkistetaan numerojärjestyksessä: suljettu (2) ennen liian lyhyttä (3).</summary>
    [Fact]
    public void Luo_SuljettuJaLiianLyhyt_HylkaaSuljettu()
    {
        Result<Booking> booking = Create(Fixture.Monday(6, 45), Fixture.Monday(7), Fixture.Now);

        Assert.Equal(RuleCodes.Closed, booking.Violation.Code);
    }

    /// <summary>PS5 ja TV-tilan Switch varaavat yhteisen TV:n, käsikonsoli ei.</summary>
    [Fact]
    public void Luo_Konsolit_KiinnittaaTvnKayton()
    {
        // spec 001 kriteerit 28 ja 29
        TimeSlot slot = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(11)).Value;
        Booking ps5 = Booking.Create(Fixture.User123, Fixture.Station("PS5", Platform.PlayStation5), slot, null, Fixture.Room(), Fixture.Now).Value;
        Booking handheld = Booking.Create(Fixture.User456, Fixture.Station("SWITCH", Platform.NintendoSwitch), slot, SwitchMode.Handheld, Fixture.Room(), Fixture.Now).Value;

        Assert.True(ps5.UsesSharedTv);
        Assert.False(handheld.UsesSharedTv);
    }

    /// <summary>Peruttu varaus ei ole voimassa eikä kuluta kiintiötä.</summary>
    [Fact]
    public void OnVoimassa_Peruttu_EiVoimassa()
    {
        // spec 001 kriteeri 37, spec 002 kriteeri 4
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(12));
        Assert.True(booking.IsActive(Fixture.Now));

        booking.Cancel(Fixture.User123, CancellationReason.Booker, Fixture.Now);

        Assert.False(booking.IsActive(Fixture.Now));
        Assert.Equal(BookingState.Cancelled, booking.StatusAt(Fixture.Now));
    }

    /// <summary>Ennen alkua peruminen kirjaa perujan ja syyn.</summary>
    [Fact]
    public void Peru_EnnenAlkua_KirjaaPerujanJaSyyn()
    {
        // spec 002 kriteeri 2
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result cancelled = booking.Cancel(Fixture.Admin900, CancellationReason.RoomEvent, Fixture.Monday(9, 59));

        Assert.True(cancelled.IsSuccess);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(Fixture.Admin900, booking.CancelledBy);
        Assert.Equal(CancellationReason.RoomEvent, booking.CancellationReason);
    }

    /// <summary>
    /// Kellotesti: sama varaus, kello siirretään alun yli, ja peruminen hylätään, perui sen kuka tahansa.
    /// Todistaa, että kelloa ei lueta koneesta.
    /// </summary>
    /// <param name="reason">Perumisen syy.</param>
    [Theory]
    [InlineData(CancellationReason.Booker)]
    [InlineData(CancellationReason.Admin)]
    public void Peru_KelloSiirretaanAlunYli_HylkaaJoAlkanut(CancellationReason reason)
    {
        // arkkitehtuuri.md, Testit: kellotesti; Valmis: "perui sen kuka tahansa"
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));
        DateTimeOffset now = Fixture.Monday(9, 59);
        Assert.True(booking.StatusAt(now) == BookingState.Active);

        now = now.AddMinutes(1);
        Result cancelled = booking.Cancel(Fixture.Admin900, reason, now);

        Assert.Equal(RuleCodes.AlreadyStarted, cancelled.Violation.Code);
        Assert.Equal(BookingStatus.Active, booking.Status);
    }

    /// <summary>Jo perutun varauksen perumista ei tehdä kahdesti.</summary>
    [Fact]
    public void Peru_JoPeruttu_HylkaaJoPeruttu()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));
        booking.Cancel(Fixture.User123, CancellationReason.Booker, Fixture.Now);

        Assert.Equal(RuleCodes.AlreadyCancelled, booking.Cancel(Fixture.User123, CancellationReason.Booker, Fixture.Now).Violation.Code);
    }

    /// <summary>Lopun jälkeen varaus on laskennallisesti päättynyt; tallennettu tila pysyy.</summary>
    [Fact]
    public void TilaHetkella_LopunJalkeen_Paattynyt()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Assert.Equal(BookingState.Active, booking.StatusAt(Fixture.Monday(10, 59)));
        Assert.Equal(BookingState.Ended, booking.StatusAt(Fixture.Monday(11)));
        Assert.Equal(BookingStatus.Active, booking.Status);
    }

    /// <summary>Ennen alkua varauksen voi siirtää toiselle pisteelle ja välille.</summary>
    [Fact]
    public void Siirra_EnnenAlkua_VaihtaaPisteenJaValin()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result moved = booking.Move(Fixture.Station("PC-5"), Fixture.Slot(Fixture.Monday(12), Fixture.Monday(13)).Value, null, Fixture.Room(), Fixture.Now);

        Assert.True(moved.IsSuccess);
        Assert.Equal("PC-5", booking.StationCode);
        Assert.Equal(Fixture.Monday(12), booking.Slot.Start);
    }

    /// <summary>Alkanutta varausta ei voi siirtää.</summary>
    [Fact]
    public void Siirra_Alkanut_HylkaaJoAlkanut()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result moved = booking.Move(Fixture.Station(), Fixture.Slot(Fixture.Monday(12), Fixture.Monday(13)).Value, null, Fixture.Room(), Fixture.Monday(10, 15));

        Assert.Equal(RuleCodes.AlreadyStarted, moved.Violation.Code);
    }

    /// <summary>Siirron uusi väli tarkistetaan kuin uusi varaus.</summary>
    [Fact]
    public void Siirra_UusiValiSuljettu_HylkaaSuljettu()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result moved = booking.Move(Fixture.Station(), Fixture.Slot(Fixture.Monday(15, 30), Fixture.Monday(16, 30)).Value, null, Fixture.Room(), Fixture.Now);

        Assert.Equal(RuleCodes.Closed, moved.Violation.Code);
        Assert.Equal(Fixture.Monday(10), booking.Slot.Start);
    }

    /// <summary>Pidennys ennen alkua onnistuu enimmäiskestoon asti.</summary>
    [Fact]
    public void Pidenna_EnnenAlkua_EnimmaiskestoonAsti()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Assert.True(booking.Extend(Fixture.Station(), Fixture.Monday(14), Fixture.Room(), Fixture.Now).IsSuccess);
        Assert.Equal(RuleCodes.TooLong, booking.Extend(Fixture.Station(), Fixture.Monday(14, 15), Fixture.Room(), Fixture.Now).Violation.Code);
    }

    /// <summary>Alkanutta varausta ei pidennetä (tilaus X17).</summary>
    [Fact]
    public void Pidenna_Alkanut_HylkaaJoAlkanut()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Assert.Equal(RuleCodes.AlreadyStarted, booking.Extend(Fixture.Station(), Fixture.Monday(12), Fixture.Room(), Fixture.Monday(10, 30)).Violation.Code);
    }

    /// <summary>
    /// Asetuksen muutos ei muuta vanhaa varausta, mutta uusi varaus tarkistetaan uusilla arvoilla ilman koodimuutosta.
    /// </summary>
    [Fact]
    public void Luo_AsetuksetVaihtuvat_VanhaPysyyUusiTarkistetaanUusilla()
    {
        // arkkitehtuuri.md, Valmis; kielto 9
        GameRoom room = Fixture.Room();
        Booking old = Booking.Create(Fixture.User123, Fixture.Station(), Fixture.Slot(Fixture.Monday(10), Fixture.Monday(14)).Value, null, room, Fixture.Now).Value;

        room.ChangePolicy(Fixture.Policy(maximumHours: 2));
        Result<Booking> renewed = Booking.Create(Fixture.User456, Fixture.Station("PC-5"), Fixture.Slot(Fixture.Monday(10), Fixture.Monday(14)).Value, null, room, Fixture.Now);

        Assert.Equal(TimeSpan.FromHours(4), old.Slot.Duration);
        Assert.Equal(RuleCodes.TooLong, renewed.Violation.Code);
    }

    /// <summary>Sääntö 10 on poistettu (C4): saapumatta jäänyt varaus pysyy voimassa.</summary>
    [Fact]
    public void TilaHetkella_AlunJalkeenIlmanToimia_PysyyVoimassa()
    {
        // spec 003 kriteeri 9
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Assert.Equal(BookingState.Active, booking.StatusAt(Fixture.Monday(10, 16)));
        Assert.True(booking.IsActive(Fixture.Monday(10, 16)));
    }

    /// <summary>Sääntö 11: käynnissä olevan lopetus siirtää lopun aikayksikön rajalle ylöspäin, ja piste vapautuu siitä.</summary>
    [Fact]
    public void LopetaEtuajassa_Kaynnissa_LoppuSeuraavalleRajalle()
    {
        // spec 003 kriteeri 1
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result ended = booking.EndEarly(Fixture.User123, Fixture.Monday(10, 20), Fixture.Policy());

        Assert.True(ended.IsSuccess);
        Assert.Equal(Fixture.Monday(10, 30), booking.Slot.End);
        Assert.Equal(Fixture.Monday(10, 20), booking.EndedEarlyAt);
        Assert.Equal(Fixture.User123, booking.EndedEarlyBy);
        Assert.Equal(BookingState.Active, booking.StatusAt(Fixture.Monday(10, 20)));
        Assert.Equal(BookingState.Ended, booking.StatusAt(Fixture.Monday(10, 30)));
    }

    /// <summary>Aikayksikön rajalla lopetettu päättyy lopetushetkeen.</summary>
    [Fact]
    public void LopetaEtuajassa_AikayksikonRajalla_LoppuLopetushetki()
    {
        // spec 003 kriteeri 5
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        booking.EndEarly(Fixture.User123, Fixture.Monday(10, 30), Fixture.Policy());

        Assert.Equal(Fixture.Monday(10, 30), booking.Slot.End);
    }

    /// <summary>Alkamatonta tai päättynyttä varausta ei lopeteta.</summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    [Theory]
    [InlineData(9, 55)]
    [InlineData(11, 0)]
    [InlineData(11, 5)]
    public void LopetaEtuajassa_EiKaynnissa_HylkaaEiKaynnissa(int hour, int minute)
    {
        // spec 003 kriteeri 6
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result ended = booking.EndEarly(Fixture.User123, Fixture.Monday(hour, minute), Fixture.Policy());

        Assert.Equal(RuleCodes.NotInProgress, ended.Violation.Code);
        Assert.Equal(Fixture.Monday(11), booking.Slot.End);
    }

    /// <summary>Perutun varauksen lopetus hylätään.</summary>
    [Fact]
    public void LopetaEtuajassa_Peruttu_HylkaaJoPeruttu()
    {
        // spec 003 kriteeri 6
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));
        booking.Cancel(Fixture.User123, CancellationReason.Booker, Fixture.Now);

        Assert.Equal(RuleCodes.AlreadyCancelled, booking.EndEarly(Fixture.User123, Fixture.Monday(10, 20), Fixture.Policy()).Violation.Code);
    }

    /// <summary>Lopetettua varausta ei lopeteta uudelleen, eikä uusi yritys muuta loppua tai lopetushetkeä.</summary>
    [Fact]
    public void LopetaEtuajassa_JoLopetettu_HylkaaJoLopetettu()
    {
        // spec 003 kriteeri 12
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));
        booking.EndEarly(Fixture.User123, Fixture.Monday(10, 20), Fixture.Policy());

        Result again = booking.EndEarly(Fixture.Admin900, Fixture.Monday(10, 25), Fixture.Policy());

        Assert.Equal(RuleCodes.AlreadyEnded, again.Violation.Code);
        Assert.Equal(Fixture.Monday(10, 30), booking.Slot.End);
        Assert.Equal(Fixture.Monday(10, 20), booking.EndedEarlyAt);
        Assert.Equal(Fixture.User123, booking.EndedEarlyBy);
    }

    /// <summary>Alkuhetkellä lopetettu varaa yhden aikayksikön, jotta väli ei ole tyhjä.</summary>
    [Fact]
    public void LopetaEtuajassa_Alkuhetkella_YksiAikayksikko()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        booking.EndEarly(Fixture.User123, Fixture.Monday(10), Fixture.Policy());

        Assert.Equal(Fixture.Monday(10, 15), booking.Slot.End);
    }

    /// <summary>Viimeisessä aikayksikössä lopetettu päättyy alkuperäiseen loppuun.</summary>
    [Fact]
    public void LopetaEtuajassa_ViimeisessaYksikossa_LoppuEnnallaan()
    {
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result ended = booking.EndEarly(Fixture.User123, Fixture.Monday(10, 50), Fixture.Policy());

        Assert.True(ended.IsSuccess);
        Assert.Equal(Fixture.Monday(11), booking.Slot.End);
        Assert.Equal(Fixture.Monday(10, 50), booking.EndedEarlyAt);
    }

    /// <summary>Varausta voi muuttaa (peru, siirrä, pidennä) vain ennen alkua; sallitut toiminnot lasketaan tästä (ADR 0010).</summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <param name="expected">Voiko muuttaa.</param>
    [Theory]
    [InlineData(8, 0, true)]
    [InlineData(9, 59, true)]
    [InlineData(10, 0, false)]
    [InlineData(10, 15, false)]
    [InlineData(11, 5, false)]
    public void VoikoMuuttaa_Kellonaika_VainEnnenAlkua(int hour, int minute, bool expected)
    {
        // spec 004 kriteeri 21
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Assert.Equal(expected, booking.CanChange(Fixture.Monday(hour, minute)).IsSuccess);
    }

    /// <summary>Perutun varauksen muutos hylätään.</summary>
    [Fact]
    public void VoikoMuuttaa_Peruttu_HylkaaJoPeruttu()
    {
        // spec 004 kriteeri 21
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));
        booking.Cancel(Fixture.User123, CancellationReason.Booker, Fixture.Now);

        Assert.Equal(RuleCodes.AlreadyCancelled, booking.CanChange(Fixture.Now).Violation.Code);
    }

    /// <summary>Varauksen voi lopettaa vain käynnissä; tarkistus ei muuta varausta (ADR 0010).</summary>
    /// <param name="hour">Tunti.</param>
    /// <param name="minute">Minuutti.</param>
    /// <param name="expected">Voiko lopettaa.</param>
    [Theory]
    [InlineData(9, 55, false)]
    [InlineData(10, 0, true)]
    [InlineData(10, 20, true)]
    [InlineData(10, 59, true)]
    [InlineData(11, 0, false)]
    [InlineData(11, 5, false)]
    public void VoikoLopettaa_Kellonaika_VainKaynnissa(int hour, int minute, bool expected)
    {
        // spec 003 kriteeri 11
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));

        Result result = booking.CanEndEarly(Fixture.Monday(hour, minute));

        Assert.Equal(expected, result.IsSuccess);
        Assert.Equal(Fixture.Monday(11), booking.Slot.End);
        Assert.Null(booking.EndedEarlyAt);
    }

    /// <summary>Perutun varauksen lopetus hylätään jo tarkistuksessa.</summary>
    [Fact]
    public void VoikoLopettaa_Peruttu_HylkaaJoPeruttu()
    {
        // spec 003 kriteeri 11
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));
        booking.Cancel(Fixture.User123, CancellationReason.Booker, Fixture.Now);

        Assert.Equal(RuleCodes.AlreadyCancelled, booking.CanEndEarly(Fixture.Monday(10, 20)).Violation.Code);
    }

    /// <summary>
    /// Lopetettu varaus on käynnissä uuteen loppuunsa asti, mutta sitä ei voi lopettaa uudelleen (ADR 0010). Myös alkuhetkellä
    /// lopetettu (loppu yhden aikayksikön päässä) ja viimeisessä yksikössä lopetettu (loppu ennallaan).
    /// </summary>
    /// <param name="endedMinute">Lopetuksen minuutti klo 10 jälkeen.</param>
    /// <param name="checkMinute">Tarkistuksen minuutti klo 10 jälkeen, ennen uutta loppua.</param>
    [Theory]
    [InlineData(20, 25)]
    [InlineData(0, 5)]
    [InlineData(50, 55)]
    public void VoikoLopettaa_JoLopetettu_HylkaaJoLopetettu(int endedMinute, int checkMinute)
    {
        // spec 003 kriteeri 12
        Booking booking = Fixture.Booking(Fixture.Monday(10), Fixture.Monday(11));
        booking.EndEarly(Fixture.User123, Fixture.Monday(10, endedMinute), Fixture.Policy());

        Assert.True(booking.Slot.Contains(Fixture.Monday(10, checkMinute)));
        Assert.Equal(RuleCodes.AlreadyEnded, booking.CanEndEarly(Fixture.Monday(10, checkMinute)).Violation.Code);
    }

    private static Result<Booking> Create(DateTimeOffset start, DateTimeOffset end, DateTimeOffset now) =>
        Booking.Create(Fixture.User123, Fixture.Station(), Fixture.Slot(start, end).Value, null, Fixture.Room(), now);
}
