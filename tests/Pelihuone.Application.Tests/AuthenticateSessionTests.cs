using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Tunnista istunto -use casen testit: sääntö 23 ja rooli joka pyynnöllä (sääntö 20).
/// </summary>
public sealed class AuthenticateSessionTests
{
    private readonly TestWorld _world = new();

    /// <summary>Käyttö pitää istunnon voimassa; 24 tuntia käyttämättä vanhentaa sen.</summary>
    [Fact]
    public async Task Tunnista_KayttoJaKayttamattomyys_VanheneeVasta24TunninTauonJalkeen()
    {
        // spec 005 kriteerit 24 ja 25
        string token = await LoginAsync();
        DateTimeOffset start = _world.Clock.Now();

        _world.Clock.Set(start.AddHours(20));
        Result<AuthenticatedUser> at20 = await Authenticate(token);
        _world.Clock.Set(start.AddHours(40));
        Result<AuthenticatedUser> at40 = await Authenticate(token);
        _world.Clock.Set(start.AddHours(64));
        Result<AuthenticatedUser> at64 = await Authenticate(token);

        Assert.True(at20.IsSuccess);
        Assert.True(at40.IsSuccess);
        Assert.Equal(RuleCodes.SessionExpired, at64.Violation.Code);
    }

    /// <summary>Tuntematon tunniste hylätään.</summary>
    [Fact]
    public async Task Tunnista_TuntematonTunniste_HylkaaIstuntoVanhentunut()
    {
        // spec 005 kriteeri 23
        Assert.Equal(RuleCodes.SessionExpired, (await Authenticate("ei-ole")).Violation.Code);
    }

    /// <summary>Rooli luetaan käyttäjältä joka kerta, joten muutos tulee voimaan heti.</summary>
    [Fact]
    public async Task Tunnista_RooliMuuttuu_UusiRooliHeti()
    {
        // spec 005 kriteeri 38
        string token = await LoginAsync();
        _world.Database.Users.Single(u => u.Email.Value == "uusi@edu.xamk.fi").AssignRole(Role.Admin);

        Assert.Equal(Role.Admin, (await Authenticate(token)).Value.Role);
    }

    private Task<Result<AuthenticatedUser>> Authenticate(string token) =>
        _world.Visitor.AuthenticateSession.Execute(new AuthenticateSessionCommand(token), CancellationToken.None);

    private async Task<string> LoginAsync()
    {
        await _world.Visitor.RequestCode("uusi@edu.xamk.fi");
        return (await _world.Visitor.Login("uusi@edu.xamk.fi", _world.Mail.Sent.Last().Code)).Value.SessionToken;
    }
}
