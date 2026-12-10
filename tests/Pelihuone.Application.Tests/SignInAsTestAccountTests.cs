using Pelihuone.Application.Auth;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Testikäyttäjät kehitysympäristössä (spec 015, ADR 0009).
/// </summary>
public sealed class SignInAsTestAccountTests
{
    private static readonly TestAccounts _accounts = new([
        new TestAccount("opiskelija", "Testiopiskelija", Role.Student),
        new TestAccount("admin", "Testiadmin", Role.Admin),
    ]);

    private readonly TestWorld _world = new();

    /// <summary>Ensimmäinen kirjautuminen.</summary>
    [Fact]
    public async Task Kirjaudu_EnsimmainenKerta_LuoKayttajanNimellaJaHyvaksynnalla()
    {
        // spec 015 kriteerit 2 ja 3
        Result<LoggedIn> loggedIn = await _world.Visitor.SignInAsTestAccount(_accounts, "opiskelija");

        User user = _world.Database.Users.Single(u => u.Id == loggedIn.Value.UserId);
        Assert.Equal(Role.Student, loggedIn.Value.Role);
        Assert.Equal("Testiopiskelija", loggedIn.Value.DisplayName);
        Assert.Equal("opiskelija@testikayttaja.invalid", user.Email.Value);
        Assert.True(user.HasAcceptedGuidelines(1));
        Assert.Single(_world.Database.Sessions, s => s.UserId == user.Id);
        Assert.NotEqual(loggedIn.Value.SessionToken, _world.Database.Sessions.Single(s => s.UserId == user.Id).TokenHash);
    }

    /// <summary>Toinen kirjautuminen.</summary>
    [Fact]
    public async Task Kirjaudu_UudelleenKirjainkoostaRiippumatta_SamaKayttajaUusiIstunto()
    {
        // spec 015 kriteeri 4
        Result<LoggedIn> first = await _world.Visitor.SignInAsTestAccount(_accounts, "admin");
        int users = _world.Database.Users.Count;

        Result<LoggedIn> second = await _world.Visitor.SignInAsTestAccount(_accounts, " Admin ");

        Assert.Equal(first.Value.UserId, second.Value.UserId);
        Assert.Equal(Role.Admin, second.Value.Role);
        Assert.NotEqual(first.Value.SessionToken, second.Value.SessionToken);
        Assert.Equal(users, _world.Database.Users.Count);
        Assert.Equal(2, _world.Database.Sessions.Count(s => s.UserId == first.Value.UserId));
    }

    /// <summary>Tuntematon tunnus ja ominaisuus pois käytöstä.</summary>
    [Fact]
    public async Task Kirjaudu_TuntematonTaiEiKaytossa_EiLoydyEikaKayttajaa()
    {
        // spec 015 kriteerit 6 ja 7
        int users = _world.Database.Users.Count;

        Result<LoggedIn> unknown = await _world.Visitor.SignInAsTestAccount(_accounts, "ei-ole");
        Result<LoggedIn> disabled = await _world.Visitor.SignInAsTestAccount(TestAccounts.None, "opiskelija");

        Assert.Equal(RuleCodes.NotFound, unknown.Violation.Code);
        Assert.Equal(RuleCodes.NotFound, disabled.Violation.Code);
        Assert.Equal(users, _world.Database.Users.Count);
        Assert.Empty(_world.Database.Sessions);
    }

    /// <summary>Rooli konfiguraatiosta.</summary>
    [Fact]
    public async Task Kirjaudu_AdminVaihtoiRoolin_KonfiguraationRooliPalautuu()
    {
        // spec 015 kriteeri 8
        Result<LoggedIn> first = await _world.Visitor.SignInAsTestAccount(_accounts, "admin");
        _world.Database.Users.Single(u => u.Id == first.Value.UserId).AssignRole(Role.Student);

        Result<LoggedIn> again = await _world.Visitor.SignInAsTestAccount(_accounts, "admin");

        Assert.Equal(Role.Admin, again.Value.Role);
    }

    /// <summary>Uusi sääntöversio.</summary>
    [Fact]
    public async Task Kirjaudu_UusiSaantoversioJulkaistu_HyvaksyntaaEiTehdaPuolesta()
    {
        // spec 015 kriteeri 8: testikäyttäjäkin hyväksyy myöhemmin julkaistun version itse (sääntö 24).
        Result<LoggedIn> first = await _world.Visitor.SignInAsTestAccount(_accounts, "opiskelija");
        RoomGuidelines current = _world.Database.Guidelines.Single();
        _world.Database.Guidelines.Add(current.Revise("Uudet säännöt.", null, null, _world.Clock.Now()).Value);

        await _world.Visitor.SignInAsTestAccount(_accounts, "opiskelija");

        Assert.False(_world.Database.Users.Single(u => u.Id == first.Value.UserId).HasAcceptedGuidelines(2));
    }

    /// <summary>Listaus.</summary>
    [Fact]
    public async Task Listaa_KaytossaJaEiKaytossa()
    {
        // spec 015 kriteerit 1 ja 7
        Result<IReadOnlyList<TestAccount>> enabled = await new ListTestAccounts(_accounts).Execute(new ListTestAccountsQuery(), CancellationToken.None);
        Result<IReadOnlyList<TestAccount>> disabled = await new ListTestAccounts(TestAccounts.None).Execute(new ListTestAccountsQuery(), CancellationToken.None);

        Assert.Equal(["opiskelija", "admin"], enabled.Value.Select(a => a.Key));
        Assert.Equal(RuleCodes.NotFound, disabled.Violation.Code);
    }
}
