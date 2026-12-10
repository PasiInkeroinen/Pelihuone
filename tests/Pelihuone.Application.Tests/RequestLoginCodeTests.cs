using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Pyydä kirjautumiskoodi -use casen testit: sääntö 22 (sallittu domain, pyyntöraja, vain tiiviste).
/// </summary>
public sealed class RequestLoginCodeTests
{
    private readonly TestWorld _world = new();

    /// <summary>Sallitun domainin osoitteeseen lähtee koodi, ja vain sen tiiviste tallentuu.</summary>
    [Fact]
    public async Task Pyyda_SallittuDomain_LahettaaJaTallentaaVainTiivisteen()
    {
        // spec 005 kriteerit 1 ja 10
        Result<LoginCodeRequested> requested = await _world.Visitor.RequestCode("uusi@edu.xamk.fi");

        (Domain.Users.Email to, string code) = Assert.Single(_world.Mail.Sent);
        Assert.True(requested.IsSuccess);
        Assert.Equal("uusi@edu.xamk.fi", to.Value);
        Assert.Matches(@"^\d{6}$", code);
        // Tallennettu arvo on tiivistäjän tulos, ei koodi; oikea SHA-256 todistetaan API-testissä (kriteeri 10).
        Assert.Equal(_world.Hasher.Hash($"uusi@edu.xamk.fi:{code}"), _world.Database.LoginCodes.Single().CodeHash);
        Assert.NotEqual(code, _world.Database.LoginCodes.Single().CodeHash);
    }

    /// <summary>Muun domainin osoitteeseen ei lähde koodia.</summary>
    [Fact]
    public async Task Pyyda_KieltyDomain_HylkaaDomainEiSallittu()
    {
        // spec 005 kriteeri 4
        Result<LoginCodeRequested> requested = await _world.Visitor.RequestCode("joku@gmail.com");

        Assert.Equal(RuleCodes.DomainNotAllowed, requested.Violation.Code);
        Assert.Empty(_world.Mail.Sent);
        Assert.Empty(_world.Database.LoginCodes);
    }

    /// <summary>Rikkinäinen osoite hylätään.</summary>
    [Fact]
    public async Task Pyyda_RikkinainenOsoite_HylkaaVirheellinenArvo()
    {
        // spec 005 kriteeri 6
        Assert.Equal(RuleCodes.InvalidValue, (await _world.Visitor.RequestCode("ei-osoite")).Violation.Code);
    }

    /// <summary>Neljäs pyyntö ikkunan sisällä hylätään, ja odotusaika kerrotaan; ikkunan jälkeen onnistuu.</summary>
    [Fact]
    public async Task Pyyda_NeljasIkkunassa_HylkaaLiianMontaPyyntoa()
    {
        // spec 005 kriteerit 8 ja 9
        for (int i = 0; i < 3; i++)
        {
            Assert.True((await _world.Visitor.RequestCode("uusi@edu.xamk.fi")).IsSuccess);
        }

        Result<LoginCodeRequested> fourth = await _world.Visitor.RequestCode("uusi@edu.xamk.fi");
        _world.Clock.Set(_world.Clock.Now().AddMinutes(15));
        Result<LoginCodeRequested> later = await _world.Visitor.RequestCode("uusi@edu.xamk.fi");

        Assert.Equal(RuleCodes.TooManyRequests, fourth.Violation.Code);
        Assert.Equal("900", fourth.Violation.Details["sekunnit"]);
        Assert.True(later.IsSuccess);
        Assert.Equal(4, _world.Mail.Sent.Count);
    }

    /// <summary>Pyyntöraja on osoitekohtainen.</summary>
    [Fact]
    public async Task Pyyda_EriOsoite_OmaRaja()
    {
        for (int i = 0; i < 3; i++)
        {
            await _world.Visitor.RequestCode("uusi@edu.xamk.fi");
        }

        Assert.True((await _world.Visitor.RequestCode("toinen@edu.xamk.fi")).IsSuccess);
    }
}
