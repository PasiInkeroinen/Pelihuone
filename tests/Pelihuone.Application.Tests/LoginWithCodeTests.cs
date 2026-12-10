using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Kirjaudu koodilla -use casen testit: säännöt 22 ja 23.
/// </summary>
public sealed class LoginWithCodeTests
{
    private const string Address = "uusi@edu.xamk.fi";
    private readonly TestWorld _world = new();

    /// <summary>Oikea koodi luo uuden opiskelijan ja istunnon, josta tallentuu vain tiiviste.</summary>
    [Fact]
    public async Task Kirjaudu_OikeaKoodiUusiOsoite_LuoOpiskelijanJaIstunnon()
    {
        // spec 005 kriteerit 12, 13 ja 28
        string code = await RequestAsync();

        Result<LoggedIn> loggedIn = await _world.Visitor.Login(Address, code);

        User user = _world.Database.Users.Single(u => u.Email.Value == Address);
        Assert.Equal(Role.Student, loggedIn.Value.Role);
        Assert.Equal(user.Id, loggedIn.Value.UserId);
        Assert.Null(user.DisplayName);
        Assert.NotEqual(loggedIn.Value.SessionToken, _world.Database.Sessions.Single().TokenHash);
    }

    /// <summary>Olemassa oleva admin kirjautuu roolillaan.</summary>
    [Fact]
    public async Task Kirjaudu_OlemassaOlevaAdmin_RooliAdmin()
    {
        // spec 005 kriteeri 14
        _world.AddUser("eka.admin@xamk.fi", Role.Admin, null, acceptGuidelines: false);
        await _world.Visitor.RequestCode("eka.admin@xamk.fi");

        Result<LoggedIn> loggedIn = await _world.Visitor.Login("eka.admin@xamk.fi", _world.Mail.Sent.Last().Code);

        Assert.Equal(Role.Admin, loggedIn.Value.Role);
    }

    /// <summary>Väärä, vanhentunut, käytetty tai toisen osoitteen koodi hylätään.</summary>
    [Fact]
    public async Task Kirjaudu_KelpaamatonKoodi_HylkaaKoodiVirheellinen()
    {
        // spec 005 kriteerit 15, 17 ja 19
        string code = await RequestAsync();

        Result<LoggedIn> wrong = await _world.Visitor.Login(Address, "000000");
        Result<LoggedIn> otherAddress = await _world.Visitor.Login("toinen@edu.xamk.fi", code);
        Result<LoggedIn> first = await _world.Visitor.Login(Address, code);
        Result<LoggedIn> again = await _world.Visitor.Login(Address, code);

        Assert.Equal(RuleCodes.InvalidCode, wrong.Violation.Code);
        Assert.Equal(RuleCodes.InvalidCode, otherAddress.Violation.Code);
        Assert.True(first.IsSuccess);
        Assert.Equal(RuleCodes.InvalidCode, again.Violation.Code);
    }

    /// <summary>Vanhentunut koodi hylätään; kello siirretään.</summary>
    [Fact]
    public async Task Kirjaudu_KoodiVanhentunut_HylkaaKoodiVirheellinen()
    {
        // spec 005 kriteeri 16
        string code = await RequestAsync();
        _world.Clock.Set(_world.Clock.Now().AddMinutes(10));

        Assert.Equal(RuleCodes.InvalidCode, (await _world.Visitor.Login(Address, code)).Violation.Code);
    }

    /// <summary>Väärät yritykset tallentuvat, ja viides mitätöi koodin.</summary>
    [Fact]
    public async Task Kirjaudu_ViisiVaaraa_OikeakaanEiKelpaa()
    {
        // spec 005 kriteeri 18
        string code = await RequestAsync();
        for (int i = 0; i < 5; i++)
        {
            await _world.Visitor.Login(Address, "000000");
        }

        Assert.Equal(5, _world.Database.LoginCodes.Single().FailedAttempts);
        Assert.Equal(RuleCodes.InvalidCode, (await _world.Visitor.Login(Address, code)).Violation.Code);
    }

    /// <summary>Vain uusin koodi kelpaa.</summary>
    [Fact]
    public async Task Kirjaudu_VanhempiKoodi_HylataanUusinKelpaa()
    {
        // spec 005 kriteeri 11
        string first = await RequestAsync();
        string second = await RequestAsync();

        Assert.Equal(RuleCodes.InvalidCode, (await _world.Visitor.Login(Address, first)).Violation.Code);
        Assert.True((await _world.Visitor.Login(Address, second)).IsSuccess);
    }

    /// <summary>Kaksi kirjautumista luo kaksi istuntoa samalle käyttäjälle.</summary>
    [Fact]
    public async Task Kirjaudu_KaksiLaitetta_KaksiIstuntoa()
    {
        // spec 005 kriteeri 21
        Result<LoggedIn> phone = await _world.Visitor.Login(Address, await RequestAsync());
        Result<LoggedIn> laptop = await _world.Visitor.Login(Address, await RequestAsync());

        Assert.NotEqual(phone.Value.SessionToken, laptop.Value.SessionToken);
        Assert.Equal(phone.Value.UserId, laptop.Value.UserId);
        Assert.Equal(2, _world.Database.Sessions.Count);
    }

    private async Task<string> RequestAsync()
    {
        await _world.Visitor.RequestCode(Address);
        return _world.Mail.Sent.Last().Code;
    }
}
