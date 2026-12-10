using Pelihuone.Application.Events;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Listaa tapahtumat -use casen testit: kaikille näkyvä lista, nimet vain kirjautuneelle (sääntö 25), sivutus.
/// </summary>
public sealed class ListRoomEventsTests
{
    private readonly TestWorld _world = new();

    /// <summary>Vierailija näkee tapahtuman nimen ja ajan mutta ei järjestäjän nimeä.</summary>
    [Fact]
    public async Task Listaa_Vierailija_EiJarjestajanNimea()
    {
        // spec 002 kriteeri 25
        await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16));

        Page<RoomEventView> page = (await List(_world.Visitor, 1, 20)).Value;

        Assert.Equal(1, page.Total);
        Assert.Equal("Turnaus", page.Items.Single().Name);
        Assert.Null(page.Items.Single().OrganizerDisplayName);
    }

    /// <summary>Peruttu tapahtuma ei näy listassa.</summary>
    [Fact]
    public async Task Listaa_PeruttuTapahtuma_EiNay()
    {
        // spec 002 kriteeri 21
        Guid id = (await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16))).Value.RoomEvent.Id;
        await _world.As(_world.Admin900).CancelRoomEvent.Execute(new CancelRoomEventCommand(id), CancellationToken.None);

        Assert.Equal(0, (await List(_world.Visitor, 1, 20)).Value.Total);
    }

    /// <summary>Sivutus palauttaa pyydetyn sivun ja kokonaismäärän; väärä sivu hylätään.</summary>
    [Fact]
    public async Task Listaa_Sivutus_PalauttaaSivunJaKokonaismaaran()
    {
        await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16));
        await _world.As(_world.Admin900).Organize(Time.Local(2027, 1, 13, 13), Time.Local(2027, 1, 13, 16));

        Page<RoomEventView> second = (await List(_world.Visitor, 2, 1)).Value;

        Assert.Equal(2, second.Total);
        Assert.Equal(Time.Local(2027, 1, 13, 13), second.Items.Single().Start);
        Assert.Equal(RuleCodes.InvalidValue, (await List(_world.Visitor, 1, 101)).Violation.Code);
    }

    /// <summary>Tapahtuman voi perua vain admin ennen alkua; toiminnot kertovat sen pyytäjälle (ADR 0010).</summary>
    [Fact]
    public async Task Listaa_Toiminnot_PeruVainAdminilleEnnenAlkua()
    {
        // spec 002 kriteeri 28
        OrganizedRoomEvent organized = (await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16))).Value;
        Guid id = organized.RoomEvent.Id;

        Assert.Equal([RoomEventAction.Cancel], organized.RoomEvent.Actions);
        Assert.Equal([RoomEventAction.Cancel], (await List(_world.As(_world.Admin900), 1, 20)).Value.Items.Single().Actions);
        Assert.Equal([RoomEventAction.Cancel], (await Get(_world.As(_world.Admin900), id)).Value.Actions);
        Assert.Empty((await List(_world.As(_world.User123), 1, 20)).Value.Items.Single().Actions);
        Assert.Empty((await Get(_world.Visitor, id)).Value.Actions);
        _world.Clock.Set(Time.Tuesday(13, 30));
        Assert.Empty((await Get(_world.As(_world.Admin900), id)).Value.Actions);
    }

    private static Task<Result<RoomEventView>> Get(TestScope scope, Guid id) =>
        scope.GetRoomEvent.Execute(new GetRoomEventQuery(id), CancellationToken.None);

    private static Task<Result<Page<RoomEventView>>> List(TestScope scope, int pageNumber, int pageSize) =>
        scope.ListRoomEvents.Execute(new ListRoomEventsQuery(new DateOnly(2027, 1, 11), pageNumber, pageSize), CancellationToken.None);
}
