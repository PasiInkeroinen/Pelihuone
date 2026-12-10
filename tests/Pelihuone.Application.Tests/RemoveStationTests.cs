using Pelihuone.Application.Rooms;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Pelipisteen lisäyksen ja poiston testit: säännöt 20 ja 26 (spec 007).
/// </summary>
public sealed class RemoveStationTests
{
    private readonly TestWorld _world = new();

    /// <summary>Pistettä, jolla on tuleva varaus, ei poisteta; ilman varauksia poisto onnistuu.</summary>
    [Fact]
    public async Task Poista_TulevaVaraus_HylkaaPisteellaVarauksia()
    {
        // spec 007 kriteerit 10 ja 11
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));

        Result<StationView> withBooking = await Remove("PC-4");
        Result<StationView> without = await Remove("PC-6");

        Assert.Equal(RuleCodes.StationHasBookings, withBooking.Violation.Code);
        Assert.Equal(StationStatus.Removed, without.Value.Status);
    }

    /// <summary>Poistetun pisteen tunnusta ei voi käyttää uudelleen.</summary>
    [Fact]
    public async Task Lisaa_PoistetunTunnus_HylkaaTunnusKaytossa()
    {
        // spec 007 kriteeri 3
        await Remove("PC-6");

        Result<StationView> added = await _world.As(_world.Admin900).AddStation.Execute(new AddStationCommand("PC-6", Platform.Pc), CancellationToken.None);

        Assert.Equal(RuleCodes.StationCodeTaken, added.Violation.Code);
    }

    /// <summary>Opiskelija ei hallinnoi pisteitä.</summary>
    [Fact]
    public async Task Poista_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 007 kriteeri 4
        Result<StationView> removed = await _world.As(_world.User123).RemoveStation.Execute(new RemoveStationCommand("PC-6"), CancellationToken.None);

        Assert.Equal(RuleCodes.Forbidden, removed.Violation.Code);
    }

    private Task<Result<StationView>> Remove(string code) =>
        _world.As(_world.Admin900).RemoveStation.Execute(new RemoveStationCommand(code), CancellationToken.None);
}
