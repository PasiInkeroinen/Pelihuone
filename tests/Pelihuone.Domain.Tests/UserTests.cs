using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Käyttäjän testit: näyttönimi ja sääntöjen hyväksyntä (sääntö 24) sekä rooli (sääntö 20).
/// </summary>
public sealed class UserTests
{
    /// <summary>Näyttönimeksi ei voi kirjoittaa sähköpostiosoitetta.</summary>
    [Fact]
    public void AsetaNayttonimi_Sahkopostiosoite_HylkaaVirheellinenArvo()
    {
        // spec 001 kriteeri 50
        User user = Create();

        Assert.Equal(RuleCodes.InvalidValue, user.SetDisplayName("opiskelija123@example.test").Violation.Code);
        Assert.Null(user.DisplayName);
    }

    /// <summary>Kelvollinen näyttönimi tallentuu.</summary>
    [Fact]
    public void AsetaNayttonimi_Kelvollinen_Tallentuu()
    {
        User user = Create();

        Assert.True(user.SetDisplayName("  Pelaaja 123 ").IsSuccess);
        Assert.Equal("Pelaaja 123", user.DisplayName);
    }

    /// <summary>Uudempi sääntöversio pitää hyväksyä uudelleen.</summary>
    [Fact]
    public void OnHyvaksynytSaannot_UusiVersio_EiHyvaksytty()
    {
        // spec 001 kriteeri 45
        User user = Create();
        Assert.False(user.HasAcceptedGuidelines(1));

        user.AcceptGuidelines(1);

        Assert.True(user.HasAcceptedGuidelines(1));
        Assert.False(user.HasAcceptedGuidelines(2));
    }

    /// <summary>Kirjautunut käyttäjä ei voi olla vierailija.</summary>
    [Fact]
    public void Luo_Vierailija_HylkaaVirheellinenArvo()
    {
        Email email = Email.Create("opiskelija123@example.test").Value;

        Assert.Equal(RuleCodes.InvalidValue, User.Create(email, Role.Visitor, Fixture.Now).Violation.Code);
    }

    /// <summary>Admin voi nimittää opiskelijan adminiksi.</summary>
    [Fact]
    public void AnnaRooli_Admin_RooliVaihtuu()
    {
        User user = Create();

        Assert.True(user.AssignRole(Role.Admin).IsSuccess);
        Assert.Equal(Role.Admin, user.Role);
    }

    /// <summary>Uuden käyttäjän kieli on suomi ja tapahtumailmoitukset päällä; kieleksi kelpaa vain suomi tai englanti.</summary>
    [Fact]
    public void AsetaKieli_SuomiTaiEnglanti_MuutHylataan()
    {
        // spec 011 kriteeri 14
        User user = Create();

        Assert.Equal(Language.Finnish, user.Language);
        Assert.True(user.WantsEventNotifications);
        Assert.True(user.SetLanguage(Language.English).IsSuccess);
        Assert.Equal(Language.English, user.Language);
        Assert.Equal(RuleCodes.InvalidValue, user.SetLanguage((Language)7).Violation.Code);
        Assert.Equal(Language.English, user.Language);
    }

    /// <summary>Tapahtumailmoitukset voi kytkeä pois.</summary>
    [Fact]
    public void Tapahtumailmoitukset_Pois_EiHaluta()
    {
        // spec 011 kriteeri 13
        User user = Create();

        user.SetEventNotifications(false);

        Assert.False(user.WantsEventNotifications);
    }

    private static User Create() =>
        User.Create(Email.Create("opiskelija123@example.test").Value, Role.Student, Fixture.Now).Value;
}
