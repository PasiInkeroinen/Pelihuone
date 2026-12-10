using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Poista kuva (spec 013 kriteeri 8). Toteuttaa säännön 20: vain admin.
/// </summary>
public sealed class RemoveImage
{
    private readonly ICatalogRepository _catalog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public RemoveImage(ICatalogRepository catalog, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Poistaa kuvan tavuineen.
    /// </summary>
    /// <param name="command">Kuvan tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Poistetun kuvan tunniste tai sääntövirhe.</returns>
    public Task<Result<Guid>> Execute(RemoveImageCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(adminId);
        }

        return _unitOfWork.RunAsync(async () =>
        {
            RoomImage? image = await _catalog.FindImageAsync(command.ImageId, cancellationToken);
            if (image is null)
            {
                return Result<Guid>.Fail(Permissions.NotFound("Kuvaa ei ole."));
            }

            _catalog.RemoveImage(image);
            return Result<Guid>.Ok(image.Id);
        }, cancellationToken);
    }
}
