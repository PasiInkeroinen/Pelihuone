using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Varausasetusten testit: sääntö 5 (asetusten johdonmukaisuus) ja aikaisin alku (säännöt 1 ja 4, ADR 0010).
/// </summary>
public sealed class BookingPolicyTests
{
    /// <summary>Lähtötilan oletusarvot ovat johdonmukaiset.</summary>
    [Fact]
    public void Luo_OletusarvotJohdonmukaiset_Onnistuu()
    {
        BookingPolicy policy = Fixture.Policy();

        Assert.Equal(TimeSpan.FromMinutes(15), policy.TimeUnit);
        Assert.Equal(TimeSpan.FromHours(4), policy.DailyQuota);
    }

    /// <summary>Asetukset, jotka rikkovat sääntöä 5, hylätään.</summary>
    /// <param name="unit">Aikayksikkö minuutteina.</param>
    /// <param name="min">Vähimmäiskesto minuutteina.</param>
    /// <param name="max">Enimmäiskesto minuutteina.</param>
    /// <param name="quota">Päiväkiintiö minuutteina.</param>
    [Theory]
    [InlineData(45, 45, 240, 240)] // aikayksikkö ei jaa tuntia
    [InlineData(0, 30, 240, 240)] // aikayksikkö nolla
    [InlineData(15, 300, 240, 240)] // vähimmäiskesto > enimmäiskesto
    [InlineData(15, 30, 300, 240)] // enimmäiskesto > päiväkiintiö (spec 008 kriteeri 9)
    [InlineData(15, 40, 240, 240)] // vähimmäiskesto ei aikayksikön monikerta
    [InlineData(15, 0, 240, 240)] // vähimmäiskesto nolla
    public void Luo_EpajohdonmukaisetArvot_HylkaaVirheellisetAsetukset(int unit, int min, int max, int quota)
    {
        Result<BookingPolicy> policy = BookingPolicy.Create(
            TimeSpan.FromMinutes(unit),
            TimeSpan.FromMinutes(min),
            TimeSpan.FromMinutes(max),
            TimeSpan.FromMinutes(quota),
            TimeSpan.FromDays(60));

        Assert.Equal(RuleCodes.InvalidSettings, policy.Violation.Code);
    }

    /// <summary>Admin voi vaihtaa aikayksikön esim. 30 minuuttiin (tilaus Y4).</summary>
    [Fact]
    public void Luo_Aikayksikko30Min_Onnistuu()
    {
        Result<BookingPolicy> policy = BookingPolicy.Create(
            TimeSpan.FromMinutes(30),
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(4),
            TimeSpan.FromHours(4),
            TimeSpan.FromDays(60));

        Assert.True(policy.IsSuccess);
    }

    /// <summary>Aikaisin alku on nyt pyöristettynä ylöspäin aikayksikön rajalle, ja rajalla oleva hetki ei siirry (ADR 0010).</summary>
    /// <param name="unit">Aikayksikkö minuutteina.</param>
    /// <param name="minute">Kellonajan 8.xx minuutit.</param>
    /// <param name="expectedHour">Odotettu tunti.</param>
    /// <param name="expectedMinute">Odotetut minuutit.</param>
    [Theory]
    [InlineData(15, 0, 8, 0)]
    [InlineData(15, 7, 8, 15)]
    [InlineData(15, 15, 8, 15)]
    [InlineData(30, 7, 8, 30)]
    [InlineData(30, 31, 9, 0)]
    public void AikaisinAlku_Nyt_PyoristyyYlospainAikayksikkoon(int unit, int minute, int expectedHour, int expectedMinute)
    {
        // spec 006 kriteeri 14
        BookingPolicy policy = Fixture.Policy(timeUnitMinutes: unit);

        Assert.Equal(Fixture.Monday(expectedHour, expectedMinute), policy.EarliestStart(Fixture.Monday(8, minute)));
    }

    /// <summary>
    /// Aikaisin alku kelpaa säännöille 1 ja 4, mutta edellinen aikayksikön raja on menneisyydessä: sama Y5:n oletus kuin varauksessa.
    /// </summary>
    [Fact]
    public void AikaisinAlku_KeskenAikayksikon_KelpaaVaraukselleJaEdellinenRajaOnMennyt()
    {
        // spec 006 kriteeri 14
        BookingPolicy policy = Fixture.Policy();
        DateTimeOffset now = Fixture.Monday(8, 7);
        DateTimeOffset earliest = policy.EarliestStart(now);

        Result<TimeSlot> slot = TimeSlot.Create(earliest, earliest + policy.MinimumDuration, policy.TimeUnit);
        Result<TimeSlot> earlier = TimeSlot.Create(earliest - policy.TimeUnit, earliest + policy.MinimumDuration, policy.TimeUnit);

        Assert.True(slot.IsSuccess);
        Assert.True(policy.CheckWindow(slot.Value, now).IsSuccess);
        Assert.Equal(RuleCodes.InThePast, policy.CheckWindow(earlier.Value, now).Violation.Code);
    }
}
