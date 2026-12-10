using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Lue huoneen säännöt, sijainti ja Discord-linkki (spec 009 kriteeri 1). Kuka tahansa.
/// </summary>
public sealed class GetGuidelines
{
    private readonly IRoomRepository _rooms;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Huoneen säännöt.</param>
    public GetGuidelines(IRoomRepository rooms)
    {
        _rooms = rooms;
    }

    /// <summary>
    /// Lukee voimassa olevat säännöt.
    /// </summary>
    /// <param name="query">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Säännöt tai sääntövirhe <c>ei-loydy</c>.</returns>
    public async Task<Result<GuidelinesView>> Execute(GetGuidelinesQuery query, CancellationToken cancellationToken)
    {
        RoomGuidelines? guidelines = await _rooms.FindCurrentGuidelinesAsync(cancellationToken);
        return guidelines is null
            ? Result<GuidelinesView>.Fail(Permissions.NotFound("Pelihuoneen sääntöjä ei ole vielä julkaistu."))
            : Result<GuidelinesView>.Ok(GuidelinesView.From(guidelines));
    }
}
