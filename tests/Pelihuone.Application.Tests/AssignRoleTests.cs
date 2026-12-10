using Pelihuone.Application.Access;
using Pelihuone.Application.Auth;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Anna rooli -use casen testit: säännöt 20 ja 23 (spec 008).
/// </summary>
public sealed class AssignRoleTests
{
    private readonly TestWorld _world = new();

    /// <summary>Admin antaa admin-roolin; vierailijaksi ei voi asettaa; tuntematon käyttäjä ei löydy.</summary>
    [Fact]
    public async Task AnnaRooli_Admin_VainOpiskelijaTaiAdmin()
    {
        // spec 008 kriteerit 12–14
        Result<OwnAccountView> admin = await Assign(_world.Admin900, _world.User456, Role.Admin);
        Result<OwnAccountView> visitor = await Assign(_world.Admin900, _world.User456, Role.Visitor);
        Result<OwnAccountView> unknown = await Assign(_world.Admin900, Guid.NewGuid(), Role.Admin);

        Assert.Equal(Role.Admin, admin.Value.Role);
        Assert.Equal(RuleCodes.InvalidValue, visitor.Violation.Code);
        Assert.Equal(RuleCodes.NotFound, unknown.Violation.Code);
    }

    /// <summary>Opiskelija ei anna rooleja.</summary>
    [Fact]
    public async Task AnnaRooli_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 008 kriteeri 15
        Assert.Equal(RuleCodes.Forbidden, (await Assign(_world.User123, _world.User123, Role.Admin)).Violation.Code);
    }

    private Task<Result<OwnAccountView>> Assign(Guid by, Guid userId, Role role) =>
        _world.As(by).AssignRole.Execute(new AssignRoleCommand(userId, role), CancellationToken.None);
}
