using Pelihuone.Application.Availability;
using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Saatavuus nyt -näkymän testit: lasketaan joka kysymyksellä, kirjautumaton ei näe nimiä (sääntö 25).
/// </summary>
public sealed class GetAvailabilityNowTests
{
    private readonly TestWorld _world = new();

    /// <summary>Kirjautumaton näkee varatun pisteen ja sen loppuhetken mutta ei nimeä.</summary>
    [Fact]
    public async Task SaatavuusNyt_Vierailija_NakeeVaratunIlmanNimea()
    {
        // spec 001 kriteeri 48
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));
        _world.Clock.Set(Time.Monday(10, 15));

        IReadOnlyList<StationNow> stations = await Execute(_world.Visitor);
        StationNow pc4 = stations.Single(s => s.StationCode == "PC-4");

        Assert.False(pc4.IsFree);
        Assert.Equal(new DateTimeOffset(2027, 1, 11, 9, 0, 0, TimeSpan.Zero), pc4.BusyUntil);
        Assert.Null(pc4.BookerDisplayName);
        Assert.All(stations.Where(s => s.StationCode != "PC-4"), s => Assert.True(s.IsFree));
    }

    /// <summary>Kirjautunut näkee varaajan näyttönimen.</summary>
    [Fact]
    public async Task SaatavuusNyt_Kirjautunut_NakeeNayttonimen()
    {
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));
        _world.Clock.Set(Time.Monday(10, 15));

        IReadOnlyList<StationNow> stations = await Execute(_world.As(_world.User456));

        Assert.Equal("Pelaaja 123", stations.Single(s => s.StationCode == "PC-4").BookerDisplayName);
    }

    /// <summary>Vapaa piste on vapaana seuraavaan varaukseen asti.</summary>
    [Fact]
    public async Task SaatavuusNyt_TulevaVaraus_VapaanaVarauksenAlkuun()
    {
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));

        IReadOnlyList<StationNow> stations = await Execute(_world.Visitor);

        Assert.Equal(Time.Monday(10), stations.Single(s => s.StationCode == "PC-4").FreeUntil);
        Assert.Equal(Time.Monday(16), stations.Single(s => s.StationCode == "PC-5").FreeUntil);
    }

    /// <summary>TV-tilan Switch-varaus varaa myös PS5:n, mutta Switchin nimi näkyy vain Switchillä.</summary>
    [Fact]
    public async Task SaatavuusNyt_SwitchTvKaytossa_Ps5EiVapaa()
    {
        // sääntö 17
        await _world.As(_world.User456).Book("SWITCH", Time.Monday(10), Time.Monday(11), SwitchMode.Tv);
        _world.Clock.Set(Time.Monday(10, 15));

        IReadOnlyList<StationNow> stations = await Execute(_world.As(_world.User123));
        StationNow ps5 = stations.Single(s => s.StationCode == "PS5");

        Assert.False(ps5.IsFree);
        Assert.Null(ps5.BookerDisplayName);
    }

    /// <summary>Käynnissä oleva tapahtuma varaa jokaisen pisteen.</summary>
    [Fact]
    public async Task SaatavuusNyt_TapahtumaKaynnissa_KaikkiVarattu()
    {
        // spec 002 kriteeri 26
        await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16));
        _world.Clock.Set(Time.Tuesday(14));

        IReadOnlyList<StationNow> stations = await Execute(_world.Visitor);

        Assert.All(stations, s =>
        {
            Assert.False(s.IsFree);
            Assert.Equal("Turnaus", s.RoomEventName);
            Assert.Equal(new DateTimeOffset(2027, 1, 12, 14, 0, 0, TimeSpan.Zero), s.BusyUntil);
        });
    }

    /// <summary>Ennen avausta mikään piste ei ole vapaa.</summary>
    [Fact]
    public async Task SaatavuusNyt_EnnenAvausta_EiVapaita()
    {
        _world.Clock.Set(Time.Monday(6));

        IReadOnlyList<StationNow> stations = await Execute(_world.Visitor);

        Assert.Equal(8, stations.Count);
        Assert.All(stations, s => Assert.False(s.IsFree));
    }

    private static async Task<IReadOnlyList<StationNow>> Execute(TestScope scope) =>
        (await scope.GetAvailabilityNow.Execute(new GetAvailabilityNowQuery(), CancellationToken.None)).Value;
}
