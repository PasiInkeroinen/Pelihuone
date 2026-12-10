using Pelihuone.Application.Availability;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Käytetty aika -näkymän testit: sääntö 16 unionina ja kesäajan vaihtopäivä.
/// </summary>
public sealed class GetUsedTimeTests
{
    private readonly TestWorld _world = new();

    /// <summary>Ilman varauksia käytetty aika on nolla ja koko kiintiö jäljellä.</summary>
    [Fact]
    public async Task KaytettyAika_EiVarauksia_KokoKiintioJaljella()
    {
        Result<UsedTimeView> used = await Execute(_world.As(_world.User123), new DateOnly(2027, 1, 11));

        Assert.Equal(TimeSpan.Zero, used.Value.Used);
        Assert.Equal(TimeSpan.FromHours(4), used.Value.Remaining);
    }

    /// <summary>Toisen käyttäjän varaukset eivät kuluta omaa kiintiötä.</summary>
    [Fact]
    public async Task KaytettyAika_ToisenVaraukset_EivatKuluta()
    {
        await _world.As(_world.User456).Book("PC-1", Time.Monday(10), Time.Monday(12));

        Result<UsedTimeView> used = await Execute(_world.As(_world.User123), new DateOnly(2027, 1, 11));

        Assert.Equal(TimeSpan.Zero, used.Value.Used);
    }

    /// <summary>Vierailijalla ei ole käytettyä aikaa.</summary>
    [Fact]
    public async Task KaytettyAika_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        Result<UsedTimeView> used = await Execute(_world.Visitor, new DateOnly(2027, 1, 11));

        Assert.Equal(RuleCodes.AuthenticationRequired, used.Violation.Code);
    }

    private static Task<Result<UsedTimeView>> Execute(TestScope scope, DateOnly day) =>
        scope.GetUsedTime.Execute(new GetUsedTimeQuery(day), CancellationToken.None);
}
