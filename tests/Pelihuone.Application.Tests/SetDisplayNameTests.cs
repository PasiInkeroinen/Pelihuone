using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Aseta näyttönimi -use casen testit: sääntö 24.
/// </summary>
public sealed class SetDisplayNameTests
{
    private readonly TestWorld _world = new();

    /// <summary>Kelvollinen nimi tallentuu.</summary>
    [Fact]
    public async Task AsetaNimi_Kelvollinen_Tallentuu()
    {
        // spec 005 kriteeri 30
        Result<OwnAccountView> account = await Set("Pelaaja X");

        Assert.Equal("Pelaaja X", account.Value.DisplayName);
        Assert.Equal("Pelaaja X", _world.Database.Users.Single(u => u.Id == _world.User123).DisplayName);
    }

    /// <summary>Liian lyhyt nimi tai sähköpostiosoite hylätään.</summary>
    /// <param name="name">Nimi.</param>
    [Theory]
    [InlineData("X")] // spec 005 kriteeri 31
    [InlineData("opiskelija123@edu.xamk.fi")] // spec 005 kriteeri 32
    public async Task AsetaNimi_Kelpaamaton_HylkaaVirheellinenArvo(string name)
    {
        Assert.Equal(RuleCodes.InvalidValue, (await Set(name)).Violation.Code);
    }

    /// <summary>Vierailijalla ei ole nimeä.</summary>
    [Fact]
    public async Task AsetaNimi_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        Result<OwnAccountView> account = await _world.Visitor.SetDisplayName.Execute(new SetDisplayNameCommand("Pelaaja"), CancellationToken.None);

        Assert.Equal(RuleCodes.AuthenticationRequired, account.Violation.Code);
    }

    private Task<Result<OwnAccountView>> Set(string name) =>
        _world.As(_world.User123).SetDisplayName.Execute(new SetDisplayNameCommand(name), CancellationToken.None);
}
