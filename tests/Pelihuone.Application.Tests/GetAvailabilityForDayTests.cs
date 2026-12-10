using Pelihuone.Application.Availability;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Saatavuus päivälle -näkymän testit: varatut välit pisteittäin, tapahtumat ja nimien näkyvyys (sääntö 25).
/// </summary>
public sealed class GetAvailabilityForDayTests
{
    private readonly TestWorld _world = new();

    /// <summary>Kirjautunut näkee varaajan näyttönimen, vierailija ei.</summary>
    [Fact]
    public async Task SaatavuusPaivalle_KirjautunutJaVierailija_NimiVainKirjautuneelle()
    {
        // spec 001 kriteeri 49
        await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));

        DayAvailability student = await Execute(_world.As(_world.User456), new DateOnly(2027, 1, 11));
        DayAvailability visitor = await Execute(_world.Visitor, new DateOnly(2027, 1, 11));

        Assert.Equal("Pelaaja 123", student.Stations.Single(s => s.StationCode == "PC-4").Booked.Single().DisplayName);
        Assert.Null(visitor.Stations.Single(s => s.StationCode == "PC-4").Booked.Single().DisplayName);
        Assert.Equal(Time.Monday(7), student.Opens);
        Assert.Equal(Time.Monday(16), student.Closes);
    }

    /// <summary>Päivän tapahtumat ovat mukana; järjestäjän nimi vain kirjautuneelle.</summary>
    [Fact]
    public async Task SaatavuusPaivalle_Tapahtuma_MukanaIlmanNimeaVierailijalle()
    {
        await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16));

        DayAvailability visitor = await Execute(_world.Visitor, new DateOnly(2027, 1, 12));

        Assert.Equal("Turnaus", visitor.RoomEvents.Single().Name);
        Assert.Null(visitor.RoomEvents.Single().OrganizerDisplayName);
    }

    /// <summary>Suljettuna päivänä aukioloaikaa ei ole.</summary>
    [Fact]
    public async Task SaatavuusPaivalle_Lauantai_EiAukioloaikaa()
    {
        DayAvailability saturday = await Execute(_world.Visitor, new DateOnly(2027, 1, 16));

        Assert.Null(saturday.Opens);
        Assert.Equal(8, saturday.Stations.Count);
    }

    /// <summary>
    /// Aikaisin alku lasketaan kellosta ja pelihuoneen aikayksiköstä, ja uusi aikayksikkö muuttaa sen ilman koodimuutosta (ADR 0010, kielto 9).
    /// </summary>
    [Fact]
    public async Task SaatavuusPaivalle_KelloJaAikayksikko_AikaisinAlkuPyoristettyna()
    {
        // spec 006 kriteeri 14
        _world.Clock.Set(Time.Monday(8, 7));
        DayAvailability unit15 = await Execute(_world.Visitor, new DateOnly(2027, 1, 11));

        _world.Database.Room.ChangePolicy(TestWorld.Policy(timeUnitMinutes: 30));
        DayAvailability unit30 = await Execute(_world.Visitor, new DateOnly(2027, 1, 11));
        DayAvailability tuesday = await Execute(_world.Visitor, new DateOnly(2027, 1, 12));

        Assert.Equal(Time.Monday(8, 15), unit15.EarliestStart);
        Assert.Equal(Time.Monday(8, 30), unit30.EarliestStart);
        Assert.Equal(unit30.EarliestStart, tuesday.EarliestStart);
    }

    private static async Task<DayAvailability> Execute(TestScope scope, DateOnly day) =>
        (await scope.GetAvailabilityForDay.Execute(new GetAvailabilityForDayQuery(day), CancellationToken.None)).Value;
}
