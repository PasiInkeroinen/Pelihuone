using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Eston testit: sääntö 19 (esto päättyy, kun nyt ohittaa lopun).
/// </summary>
public sealed class SuspensionTests
{
    /// <summary>Esto on voimassa välillään ja päättyy ilman ajastinta.</summary>
    [Fact]
    public void OnVoimassa_KelloSiirretaanLopunYli_EiVoimassa()
    {
        // spec 001 kriteerit 39 ja 40
        Suspension suspension = Create();

        Assert.True(suspension.IsActiveAt(Fixture.Now));
        Assert.False(suspension.IsActiveAt(Fixture.Local(2027, 1, 13, 8)));
    }

    /// <summary>Eston ajalle osuva väli on estetty, sen jälkeinen ei.</summary>
    [Fact]
    public void OsuuValiin_EstonAikanaJaJalkeen_VainEstonAikana()
    {
        // spec 001 kriteerit 39 ja 40
        Suspension suspension = Create();
        TimeSlot during = Fixture.Slot(Fixture.Monday(10), Fixture.Monday(11)).Value;
        TimeSlot after = Fixture.Slot(Fixture.Local(2027, 1, 13, 10), Fixture.Local(2027, 1, 13, 11)).Value;

        Assert.True(suspension.Overlaps(during));
        Assert.False(suspension.Overlaps(after));
    }

    /// <summary>Poistettu esto ei estä.</summary>
    [Fact]
    public void Poista_EnnenLoppua_EiEnaaVoimassa()
    {
        Suspension suspension = Create();

        Assert.True(suspension.Lift(Fixture.Now).IsSuccess);
        Assert.False(suspension.IsActiveAt(Fixture.Now));
    }

    /// <summary>Mennyttä estoa ei luoda.</summary>
    [Fact]
    public void Luo_LoppuMenneisyydessa_HylkaaVirheellinenAikavali()
    {
        Result<Suspension> suspension = Suspension.Create(Fixture.User456, Fixture.Monday(6), Fixture.Monday(7), null, Fixture.Admin900, Fixture.Now);

        Assert.Equal(RuleCodes.InvalidTimeSlot, suspension.Violation.Code);
    }

    private static Suspension Create() =>
        Suspension.Create(Fixture.User456, Fixture.Monday(0), Fixture.Local(2027, 1, 13, 0), "Toistuva myöhästely", Fixture.Admin900, Fixture.Now).Value;
}
