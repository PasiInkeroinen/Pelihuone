using Pelihuone.Application.Access;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Hae käyttäjiä -use casen testit: säännöt 20 ja 25 (spec 014).
/// </summary>
public sealed class FindUsersTests
{
    private readonly TestWorld _world = new();

    /// <summary>Näyttönimen osa löytää käyttäjät kirjainkoosta välittämättä.</summary>
    [Fact]
    public async Task Hae_NayttonimenOsa_LoytaaOpiskelijat()
    {
        // spec 014 kriteeri 1
        Result<Page<UserSummaryView>> found = await Find(_world.Admin900, new FindUsersQuery("pelaaja", null, 1, 20));

        Assert.Equal(["Pelaaja 123", "Pelaaja 456"], found.Value.Items.Select(u => u.DisplayName));
        Assert.Equal(2, found.Value.Total);
        Assert.All(found.Value.Items, u => Assert.Equal(Role.Student, u.Role));
    }

    /// <summary>Osoitteella löytyy yksi käyttäjä; tuntematon tai rikkinäinen osoite antaa tyhjän listan.</summary>
    [Fact]
    public async Task Hae_Osoitteella_LoytyyVainOsoitteenOmistaja()
    {
        // spec 014 kriteeri 2
        Result<Page<UserSummaryView>> known = await Find(_world.Admin900, new FindUsersQuery(null, "opiskelija123@example.test", 1, 20));
        Result<Page<UserSummaryView>> unknown = await Find(_world.Admin900, new FindUsersQuery(null, "ei.ole@example.test", 1, 20));
        Result<Page<UserSummaryView>> broken = await Find(_world.Admin900, new FindUsersQuery(null, "ei-osoite", 1, 20));

        Assert.Equal(_world.User123, Assert.Single(known.Value.Items).Id);
        Assert.Empty(unknown.Value.Items);
        Assert.Empty(broken.Value.Items);
    }

    /// <summary>Voimassa olevan eston loppu näkyy.</summary>
    [Fact]
    public async Task Hae_Estetty_EstonLoppuNakyy()
    {
        // spec 014 kriteeri 1
        await _world.As(_world.Admin900).Suspend.Execute(new SuspendCommand(_world.User456, Time.Monday(8), Time.Local(2027, 1, 13, 0), "Myöhästely"), CancellationToken.None);

        Result<Page<UserSummaryView>> found = await Find(_world.Admin900, new FindUsersQuery("456", null, 1, 20));

        Assert.Equal(Time.Local(2027, 1, 13, 0), Assert.Single(found.Value.Items).SuspendedUntil);
    }

    /// <summary>Opiskelija ei hae käyttäjiä.</summary>
    [Fact]
    public async Task Hae_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 014 kriteeri 3
        Assert.Equal(RuleCodes.Forbidden, (await Find(_world.User123, new FindUsersQuery("Pelaaja", null, 1, 20))).Violation.Code);
    }

    private Task<Result<Page<UserSummaryView>>> Find(Guid userId, FindUsersQuery query) =>
        _world.As(userId).FindUsers.Execute(query, CancellationToken.None);
}
