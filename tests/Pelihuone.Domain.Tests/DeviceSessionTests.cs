using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Laiteistunnon testit: sääntö 23 (vanheneminen lasketaan hetkestä nyt).
/// </summary>
public sealed class DeviceSessionTests
{
    private static readonly TimeSpan _expiry = TimeSpan.FromHours(24);

    /// <summary>Käyttämätön istunto vanhenee vanhenemisajan jälkeen ilman taustaprosessia.</summary>
    [Fact]
    public void Kayta_25TuntiaKayttamatta_HylkaaIstuntoVanhentunut()
    {
        // spec 001 kriteeri 43
        DeviceSession session = DeviceSession.Create(Fixture.User123, "tiiviste", Fixture.Now).Value;

        Assert.True(session.IsValidAt(Fixture.Now.AddHours(23), _expiry));
        Assert.Equal(RuleCodes.SessionExpired, session.Touch(Fixture.Now.AddHours(25), _expiry).Violation.Code);
    }

    /// <summary>Käyttö pitää istunnon voimassa.</summary>
    [Fact]
    public void Kayta_EnnenVanhenemista_SiirtaaVanhenemista()
    {
        DeviceSession session = DeviceSession.Create(Fixture.User123, "tiiviste", Fixture.Now).Value;

        session.Touch(Fixture.Now.AddHours(20), _expiry);

        Assert.True(session.IsValidAt(Fixture.Now.AddHours(40), _expiry));
    }

    /// <summary>Uloskirjautunut istunto ei ole voimassa.</summary>
    [Fact]
    public void Paata_Uloskirjautuminen_EiVoimassa()
    {
        DeviceSession session = DeviceSession.Create(Fixture.User123, "tiiviste", Fixture.Now).Value;

        session.End(Fixture.Now);

        Assert.False(session.IsValidAt(Fixture.Now, _expiry));
        Assert.True(session.End(Fixture.Now).IsFailure);
    }
}
