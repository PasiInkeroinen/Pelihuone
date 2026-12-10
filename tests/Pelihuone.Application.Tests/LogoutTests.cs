using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Kirjaudu ulos -use casen testit: sääntö 23 (vain tämän laitteen istunto).
/// </summary>
public sealed class LogoutTests
{
    private readonly TestWorld _world = new();

    /// <summary>Uloskirjautuminen päättää vain tämän istunnon; toinen laite toimii.</summary>
    [Fact]
    public async Task KirjauduUlos_YksiLaite_ToinenToimii()
    {
        // spec 005 kriteeri 26
        LoggedIn phone = await LoginAsync();
        LoggedIn laptop = await LoginAsync();

        Result<Guid> ended = await _world.As(phone.UserId).Logout.Execute(new LogoutCommand(phone.SessionToken), CancellationToken.None);

        Assert.True(ended.IsSuccess);
        Assert.Equal(RuleCodes.SessionExpired, (await Authenticate(phone.SessionToken)).Violation.Code);
        Assert.True((await Authenticate(laptop.SessionToken)).IsSuccess);
    }

    /// <summary>Toisen käyttäjän istuntoa ei voi päättää.</summary>
    [Fact]
    public async Task KirjauduUlos_ToisenIstunto_Hylataan()
    {
        LoggedIn other = await LoginAsync();

        Result<Guid> ended = await _world.As(_world.User123).Logout.Execute(new LogoutCommand(other.SessionToken), CancellationToken.None);

        Assert.Equal(RuleCodes.SessionExpired, ended.Violation.Code);
        Assert.True((await Authenticate(other.SessionToken)).IsSuccess);
    }

    /// <summary>Vierailija ei kirjaudu ulos.</summary>
    [Fact]
    public async Task KirjauduUlos_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        // spec 005 kriteeri 27
        Result<Guid> ended = await _world.Visitor.Logout.Execute(new LogoutCommand("mikä-tahansa"), CancellationToken.None);

        Assert.Equal(RuleCodes.AuthenticationRequired, ended.Violation.Code);
    }

    private Task<Result<AuthenticatedUser>> Authenticate(string token) =>
        _world.Visitor.AuthenticateSession.Execute(new AuthenticateSessionCommand(token), CancellationToken.None);

    private async Task<LoggedIn> LoginAsync()
    {
        await _world.Visitor.RequestCode("uusi@edu.xamk.fi");
        return (await _world.Visitor.Login("uusi@edu.xamk.fi", _world.Mail.Sent.Last().Code)).Value;
    }
}
