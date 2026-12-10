using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Muuntaa pyynnön asennukset arvoiksi pelin lisäystä ja muokkausta varten.
/// </summary>
internal static class GameInstallations
{
    /// <summary>
    /// Luo asennukset; ensimmäinen virheellinen hylkää kaikki.
    /// </summary>
    /// <param name="installations">Alusta, palvelu ja oma tili.</param>
    /// <returns>Asennukset tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    internal static Result<IReadOnlyList<Installation>> Create(IEnumerable<(Platform Platform, string Service, bool OwnAccount)> installations)
    {
        List<Installation> created = [];
        foreach ((Platform platform, string service, bool ownAccount) in installations)
        {
            Result<Installation> installation = Installation.Create(platform, service, ownAccount);
            if (installation.IsFailure)
            {
                return Result<IReadOnlyList<Installation>>.Fail(installation.Violation);
            }

            created.Add(installation.Value);
        }

        return Result<IReadOnlyList<Installation>>.Ok(created);
    }
}
