using Pelihuone.Application.Availability;
using Pelihuone.Application.Bookings;
using Pelihuone.Application.Events;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Järjestä tapahtuma -use casen testit: säännöt 18 ja 20 (spec 002). Lähtötilassa on tiistaille kolme varausta.
/// </summary>
public sealed class OrganizeRoomEventTests
{
    private readonly TestWorld _world = new();
    private readonly Guid _pc4By123;
    private readonly Guid _pc5By456;
    private readonly Guid _ps5By456;

    /// <summary>
    /// Luo spec 002:n lähtötilan: 123 PC-4 12–14, 456 PC-5 13–15, 456 PS5 9–10 tiistaina.
    /// </summary>
    public OrganizeRoomEventTests()
    {
        _pc4By123 = Book(_world.User123, "PC-4", 12, 14);
        _pc5By456 = Book(_world.User456, "PC-5", 13, 15);
        _ps5By456 = Book(_world.User456, "PS5", 9, 10);
    }

    /// <summary>Tapahtuma luodaan ja sen ajalle osuvat alkamattomat varaukset perutaan syyllä tapahtuma.</summary>
    [Fact]
    public async Task Jarjesta_VarauksiaAjalla_PeruuJaPalauttaaListan()
    {
        // spec 002 kriteerit 1 ja 2
        TestScope scope = _world.As(_world.Admin900);

        Result<OrganizedRoomEvent> organized = await scope.Organize(Time.Tuesday(13), Time.Tuesday(16));

        Assert.Equal("Turnaus", organized.Value.RoomEvent.Name);
        Assert.Equal("Admin 900", organized.Value.RoomEvent.OrganizerDisplayName);
        Assert.Equal([_pc4By123, _pc5By456], organized.Value.CancelledBookings.Select(c => c.BookingId));
        Assert.Equal([_world.User123, _world.User456], organized.Value.CancelledBookings.Select(c => c.UserId));
        Assert.All(_world.Database.Bookings.Where(b => b.Id != _ps5By456), b => Assert.Equal(CancellationReason.RoomEvent, b.CancellationReason));
        Assert.Equal(1, scope.UnitOfWork.CommitCount);
    }

    /// <summary>Ajalle osumaton varaus ei muutu, ja perutut tunnit palautuvat kiintiöön.</summary>
    [Fact]
    public async Task Jarjesta_OsumatonVaraus_PysyyJaKiintioPalautuu()
    {
        // spec 002 kriteerit 3 ja 4
        await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16));

        Result<UsedTimeView> used = await _world.As(_world.User456).GetUsedTime.Execute(new GetUsedTimeQuery(new DateOnly(2027, 1, 12)), CancellationToken.None);

        Assert.Equal(BookingStatus.Active, _world.Database.Bookings.Single(b => b.Id == _ps5By456).Status);
        Assert.Equal(TimeSpan.FromMinutes(60), used.Value.Used);
    }

    /// <summary>Tapahtuma voi kestää koko aukiolopäivän ja alkaa varauksen päättymishetkellä.</summary>
    [Fact]
    public async Task Jarjesta_KokoPaivaTaiVarauksenPerään_Onnistuu()
    {
        // spec 002 kriteerit 5 ja 6
        Result<OrganizedRoomEvent> wholeDay = await _world.As(_world.Admin900).Organize(Time.Local(2027, 1, 13, 7), Time.Local(2027, 1, 13, 16));
        Result<OrganizedRoomEvent> afterBooking = await _world.As(_world.Admin900).Organize(Time.Tuesday(10), Time.Tuesday(12));

        Assert.True(wholeDay.IsSuccess);
        Assert.Empty(afterBooking.Value.CancelledBookings);
    }

    /// <summary>Päällekkäinen tapahtuma hylätään, peräkkäinen onnistuu.</summary>
    [Fact]
    public async Task Jarjesta_PaallekkainenTapahtuma_HylkaaPaallekkainenTapahtuma()
    {
        // spec 002 kriteerit 12 ja 13
        await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16));

        Result<OrganizedRoomEvent> overlapping = await _world.As(_world.Admin900).Organize(Time.Tuesday(15), Time.Tuesday(16));
        Result<OrganizedRoomEvent> before = await _world.As(_world.Admin900).Organize(Time.Tuesday(12), Time.Tuesday(13));

        Assert.Equal(RuleCodes.OverlappingRoomEvent, overlapping.Violation.Code);
        Assert.True(before.IsSuccess);
    }

    /// <summary>Jo alkanut varaus tapahtuman ajalla estää tapahtuman, eikä mitään peruta.</summary>
    [Fact]
    public async Task Jarjesta_AlkanutVarausAjalla_HylkaaEikaPeru()
    {
        // spec 002 kriteeri 14
        _world.Clock.Set(Time.Tuesday(12, 30));
        TestScope scope = _world.As(_world.Admin900);

        Result<OrganizedRoomEvent> organized = await scope.Organize(Time.Tuesday(13), Time.Tuesday(16));

        Assert.Equal(RuleCodes.StartedBookingDuringRoomEvent, organized.Violation.Code);
        Assert.Equal("PC-4", organized.Violation.Details["pelipiste"]);
        Assert.All(_world.Database.Bookings, b => Assert.Equal(BookingStatus.Active, b.Status));
        Assert.Empty(_world.Database.RoomEvents);
        Assert.Equal(0, scope.UnitOfWork.CommitCount);
    }

    /// <summary>Kun tallennus epäonnistuu, tapahtumaa ei synny (yksi yksikkö).</summary>
    [Fact]
    public async Task Jarjesta_TallennusEpaonnistuu_EiTapahtumaa()
    {
        // spec 002 kriteeri 15
        TestScope scope = _world.As(_world.Admin900);
        scope.UnitOfWork.FailOnCommit = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => scope.Organize(Time.Tuesday(13), Time.Tuesday(16)));

        Assert.Empty(_world.Database.RoomEvents);

        // Yksikkö päättyi epäonnistuneenakin, joten kirjoitusvuoro vapautui.
        Assert.Equal(1, _world.Database.WriteLock.CurrentCount);
    }

    /// <summary>Tapahtuman jälkeen sen ajalle ei voi varata, mutta ennen sitä voi.</summary>
    [Fact]
    public async Task Jarjesta_JalkeenVaraus_TapahtumanAikanaHylataan()
    {
        // spec 002 kriteerit 16 ja 17
        await _world.As(_world.Admin900).Organize(Time.Tuesday(13), Time.Tuesday(16));

        Result<BookingView> during = await _world.As(_world.User123).Book("PC-1", Time.Tuesday(15), Time.Tuesday(15, 30));
        Result<BookingView> before = await _world.As(_world.User123).Book("PC-1", Time.Tuesday(12), Time.Tuesday(13));

        Assert.Equal(RuleCodes.RoomEventInProgress, during.Violation.Code);
        Assert.True(before.IsSuccess);
    }

    /// <summary>Opiskelija ei järjestä tapahtumaa, eikä varauksia peruta.</summary>
    [Fact]
    public async Task Jarjesta_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 002 kriteeri 18
        Result<OrganizedRoomEvent> organized = await _world.As(_world.User123).Organize(Time.Tuesday(13), Time.Tuesday(16));

        Assert.Equal(RuleCodes.Forbidden, organized.Violation.Code);
        Assert.All(_world.Database.Bookings, b => Assert.Equal(BookingStatus.Active, b.Status));
    }

    /// <summary>Vierailija ei järjestä tapahtumaa.</summary>
    [Fact]
    public async Task Jarjesta_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        // spec 002 kriteeri 19
        Result<OrganizedRoomEvent> organized = await _world.Visitor.Organize(Time.Tuesday(13), Time.Tuesday(16));

        Assert.Equal(RuleCodes.AuthenticationRequired, organized.Violation.Code);
    }

    /// <summary>Tapahtuman aika tarkistetaan Domainissa (sääntö 13).</summary>
    [Fact]
    public async Task Jarjesta_SulkemisenYli_HylkaaSuljettu()
    {
        // spec 002 kriteeri 8
        Result<OrganizedRoomEvent> organized = await _world.As(_world.Admin900).Organize(Time.Tuesday(15), Time.Tuesday(17));

        Assert.Equal(RuleCodes.Closed, organized.Violation.Code);
    }

    private Guid Book(Guid userId, string station, int startHour, int endHour) =>
        _world.As(userId).Book(station, Time.Tuesday(startHour), Time.Tuesday(endHour)).GetAwaiter().GetResult().Value.Id;
}
