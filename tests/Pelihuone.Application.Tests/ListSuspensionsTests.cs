using Pelihuone.Application.Access;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Listaa estot -use casen testit: säännöt 19 ja 20 (spec 014).
/// </summary>
public sealed class ListSuspensionsTests
{
    private readonly TestWorld _world = new();

    /// <summary>Voimassa oleva esto näkyy näyttönimen kanssa; poistettu ja päättynyt eivät näy.</summary>
    [Fact]
    public async Task Listaa_VoimassaPoistettuJaPaattynyt_VainVoimassa()
    {
        // spec 014 kriteeri 4
        Guid active = await SuspendAsync(_world.User456, Time.Monday(8), Time.Local(2027, 1, 13, 0));
        Guid lifted = await SuspendAsync(_world.User123, Time.Monday(8), Time.Local(2027, 1, 13, 0));
        await _world.As(_world.Admin900).LiftSuspension.Execute(new LiftSuspensionCommand(lifted), CancellationToken.None);
        await SuspendAsync(_world.User123, Time.Monday(8), Time.Monday(9));
        _world.Clock.Set(Time.Monday(10));

        Result<IReadOnlyList<ActiveSuspensionView>> listed = await _world.As(_world.Admin900).ListSuspensions.Execute(new ListSuspensionsQuery(), CancellationToken.None);

        ActiveSuspensionView only = Assert.Single(listed.Value);
        Assert.Equal(active, only.Id);
        Assert.Equal("Pelaaja 456", only.DisplayName);
    }

    /// <summary>Opiskelija ei näe estoja.</summary>
    [Fact]
    public async Task Listaa_Opiskelija_HylkaaEiOikeutta()
    {
        Result<IReadOnlyList<ActiveSuspensionView>> listed = await _world.As(_world.User123).ListSuspensions.Execute(new ListSuspensionsQuery(), CancellationToken.None);

        Assert.Equal(RuleCodes.Forbidden, listed.Violation.Code);
    }

    private async Task<Guid> SuspendAsync(Guid userId, DateTimeOffset start, DateTimeOffset end) =>
        (await _world.As(_world.Admin900).Suspend.Execute(new SuspendCommand(userId, start, end, "Sääntörikkomus"), CancellationToken.None)).Value.Id;
}
