using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Lue oma tili -use casen testit.
/// </summary>
public sealed class GetOwnAccountTests
{
    private readonly TestWorld _world = new();

    /// <summary>Oma tili näyttää nimen, roolin ja sääntöversiot.</summary>
    [Fact]
    public async Task OmaTili_Kirjautunut_NimiRooliJaVersiot()
    {
        // spec 005 kriteeri 22
        OwnAccountView account = (await _world.As(_world.User123).GetOwnAccount.Execute(new GetOwnAccountQuery(), CancellationToken.None)).Value;

        Assert.Equal("Pelaaja 123", account.DisplayName);
        Assert.Equal(Role.Student, account.Role);
        Assert.Equal(1, account.AcceptedGuidelinesVersion);
        Assert.Equal(1, account.CurrentGuidelinesVersion);
    }

    /// <summary>Vierailijalla ei ole tiliä.</summary>
    [Fact]
    public async Task OmaTili_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        // spec 005 kriteeri 29
        Result<OwnAccountView> account = await _world.Visitor.GetOwnAccount.Execute(new GetOwnAccountQuery(), CancellationToken.None);

        Assert.Equal(RuleCodes.AuthenticationRequired, account.Violation.Code);
    }
}
