using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Pelitoiveen testit: toivottu peli on ei-tyhjä, perustelu vapaaehtoinen ja rajatun mittainen.
/// </summary>
public sealed class GameRequestTests
{
    /// <summary>Toive tallentaa toivojan ja hetken.</summary>
    [Fact]
    public void Luo_PeliJaPerustelu_Onnistuu()
    {
        // spec 009 kriteeri 9
        GameRequest request = GameRequest.Create(Fixture.User123, " Rocket League ", " Hyvä moninpeli ", Fixture.Now).Value;

        Assert.Equal(Fixture.User123, request.UserId);
        Assert.Equal("Rocket League", request.Title);
        Assert.Equal("Hyvä moninpeli", request.Reason);
        Assert.Equal(Fixture.Now, request.CreatedAt);
    }

    /// <summary>Perustelu voi puuttua.</summary>
    [Fact]
    public void Luo_PerusteluPuuttuu_Onnistuu()
    {
        GameRequest request = GameRequest.Create(Fixture.User123, "Rocket League", null, Fixture.Now).Value;

        Assert.Equal(string.Empty, request.Reason);
    }

    /// <summary>Tyhjä toive hylätään.</summary>
    [Fact]
    public void Luo_TyhjaPeli_HylkaaVirheellinenArvo()
    {
        // spec 009 kriteeri 11
        Result<GameRequest> request = GameRequest.Create(Fixture.User123, " ", null, Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, request.Violation.Code);
    }

    /// <summary>Yli 500 merkin perustelu hylätään.</summary>
    [Fact]
    public void Luo_LiianPitkaPerustelu_HylkaaVirheellinenArvo()
    {
        Result<GameRequest> request = GameRequest.Create(Fixture.User123, "Rocket League", new string('a', 501), Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, request.Violation.Code);
    }
}
