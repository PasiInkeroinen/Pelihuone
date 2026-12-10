using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Kirjautumiskoodin testit: sääntö 22 (kertakäyttöinen, voimassa rajatun ajan, yritysraja).
/// </summary>
public sealed class LoginCodeTests
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan _validity = TimeSpan.FromMinutes(10);

    /// <summary>Oikea tiiviste voimassaoloaikana kelpaa kerran.</summary>
    [Fact]
    public void Lunasta_OikeaKoodi_KelpaaKerran()
    {
        // spec 005 kriteerit 12 ja 17
        LoginCode code = Create();

        Assert.True(code.Redeem("tiiviste-oikea", Fixture.Now.AddMinutes(9), MaxAttempts).IsSuccess);
        Assert.Equal(RuleCodes.InvalidCode, code.Redeem("tiiviste-oikea", Fixture.Now.AddMinutes(9), MaxAttempts).Violation.Code);
    }

    /// <summary>Väärä tiiviste hylätään ja lasketaan yritykseksi.</summary>
    [Fact]
    public void Lunasta_VaaraKoodi_HylkaaJaLaskeeYrityksen()
    {
        // spec 005 kriteeri 15
        LoginCode code = Create();

        Assert.Equal(RuleCodes.InvalidCode, code.Redeem("tiiviste-vaara", Fixture.Now, MaxAttempts).Violation.Code);
        Assert.Equal(1, code.FailedAttempts);
        Assert.True(code.IsUsableAt(Fixture.Now));
    }

    /// <summary>Voimassaoloajan jälkeen koodi ei kelpaa; kello siirretään.</summary>
    [Fact]
    public void Lunasta_VoimassaoloOhi_HylkaaKoodiVirheellinen()
    {
        // spec 005 kriteeri 16
        LoginCode code = Create();

        Assert.Equal(RuleCodes.InvalidCode, code.Redeem("tiiviste-oikea", Fixture.Now.AddMinutes(10), MaxAttempts).Violation.Code);
    }

    /// <summary>Viides väärä yritys mitätöi koodin, eikä oikeakaan enää kelpaa.</summary>
    [Fact]
    public void Lunasta_ViisiVaaraaYritysta_KoodiMitatoityy()
    {
        // spec 005 kriteeri 18
        LoginCode code = Create();
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            code.Redeem("tiiviste-vaara", Fixture.Now, MaxAttempts);
        }

        Assert.NotNull(code.InvalidatedAt);
        Assert.Equal(RuleCodes.InvalidCode, code.Redeem("tiiviste-oikea", Fixture.Now, MaxAttempts).Violation.Code);
    }

    /// <summary>Uusi koodi mitätöi edellisen: vanha ei enää kelpaa.</summary>
    [Fact]
    public void Korvaa_UusiKoodiPyydetty_VanhaEiKelpaa()
    {
        // spec 005 kriteeri 11
        LoginCode code = Create();

        code.Supersede(Fixture.Now.AddMinutes(1));

        Assert.False(code.IsUsableAt(Fixture.Now.AddMinutes(1)));
        Assert.Equal(RuleCodes.InvalidCode, code.Redeem("tiiviste-oikea", Fixture.Now.AddMinutes(1), MaxAttempts).Violation.Code);
    }

    /// <summary>Koodi ilman tiivistettä hylätään.</summary>
    [Fact]
    public void Luo_TyhjaTiiviste_HylkaaVirheellinenArvo()
    {
        Email email = Email.Create("uusi@edu.xamk.fi").Value;

        Assert.Equal(RuleCodes.InvalidValue, LoginCode.Create(email, " ", Fixture.Now, _validity).Violation.Code);
    }

    private static LoginCode Create() =>
        LoginCode.Create(Email.Create("uusi@edu.xamk.fi").Value, "tiiviste-oikea", Fixture.Now, _validity).Value;
}
