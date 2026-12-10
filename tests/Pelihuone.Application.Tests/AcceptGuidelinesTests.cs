using Pelihuone.Application.Auth;
using Pelihuone.Application.Bookings;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Hyväksy säännöt -use casen testit: sääntö 24.
/// </summary>
public sealed class AcceptGuidelinesTests
{
    private readonly TestWorld _world = new();

    /// <summary>Uusi käyttäjä voi varata vasta nimen ja hyväksynnän jälkeen.</summary>
    [Fact]
    public async Task Hyvaksy_UusiKayttaja_VaraaVastaNimenJaHyvaksynnanJalkeen()
    {
        // spec 005 kriteerit 33 ja 34
        Guid newcomer = _world.AddUser("uusi@edu.xamk.fi", Role.Student, null, acceptGuidelines: false);

        Result<BookingView> withoutName = await _world.As(newcomer).Book("PC-4", Time.Monday(10), Time.Monday(11));
        await _world.As(newcomer).SetDisplayName.Execute(new SetDisplayNameCommand("Uusi"), CancellationToken.None);
        Result<BookingView> withoutAcceptance = await _world.As(newcomer).Book("PC-4", Time.Monday(10), Time.Monday(11));
        Result<OwnAccountView> accepted = await Accept(newcomer);
        Result<BookingView> booked = await _world.As(newcomer).Book("PC-4", Time.Monday(10), Time.Monday(11));

        Assert.Equal(RuleCodes.DisplayNameMissing, withoutName.Violation.Code);
        Assert.Equal(RuleCodes.GuidelinesNotAccepted, withoutAcceptance.Violation.Code);
        Assert.Equal(1, accepted.Value.AcceptedGuidelinesVersion);
        Assert.True(booked.IsSuccess);
    }

    /// <summary>Uusi sääntöversio pitää hyväksyä uudelleen.</summary>
    [Fact]
    public async Task Hyvaksy_UusiVersio_VaraaVastaUudenHyvaksynnanJalkeen()
    {
        // spec 005 kriteeri 35
        _world.Database.Guidelines.Add(_world.Database.Guidelines.Single().Revise("Uudet säännöt.", null, null, _world.Clock.Now()).Value);

        Result<BookingView> before = await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));
        Result<OwnAccountView> accepted = await Accept(_world.User123);
        Result<BookingView> after = await _world.As(_world.User123).Book("PC-4", Time.Monday(10), Time.Monday(11));

        Assert.Equal(RuleCodes.GuidelinesNotAccepted, before.Violation.Code);
        Assert.Equal(2, accepted.Value.CurrentGuidelinesVersion);
        Assert.True(after.IsSuccess);
    }

    /// <summary>Julkaisemattomia sääntöjä ei voi hyväksyä.</summary>
    [Fact]
    public async Task Hyvaksy_EiSaantoja_HylkaaEiLoydy()
    {
        // spec 005 kriteeri 36
        _world.Database.Guidelines.Clear();

        Assert.Equal(RuleCodes.NotFound, (await Accept(_world.User123)).Violation.Code);
    }

    private Task<Result<OwnAccountView>> Accept(Guid userId) =>
        _world.As(userId).AcceptGuidelines.Execute(new AcceptGuidelinesCommand(), CancellationToken.None);
}
