using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Lataa kuva (spec 013 kriteerit 1 ja 3–9). Toteuttaa säännöt 20 (vain admin) ja 30: kuvia tilasta enintään asetuksen verran,
/// pohjapiirroksia yksi (uusi korvaa vanhan).
/// </summary>
public sealed class UploadImage
{
    private readonly ICatalogRepository _catalog;
    private readonly ISystemSettings _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    /// <param name="settings">Kuvan enimmäiskoko ja -määrä.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public UploadImage(ICatalogRepository catalog, ISystemSettings settings, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Tallentaa kuvan.
    /// </summary>
    /// <param name="command">Laji, tavut ja kuvateksti.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Kuvan tiedot tai sääntövirhe.</returns>
    public Task<Result<RoomImageView>> Execute(UploadImageCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<RoomImageView>.Fail(adminId.Violation));
        }

        Result<RoomImage> image = RoomImage.Create(command.Kind, command.Data, command.Caption, _settings.ImageMaxBytes, adminId.Value, _clock.Now());
        if (image.IsFailure)
        {
            return Task.FromResult(Result<RoomImageView>.Fail(image.Violation));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            IReadOnlyList<RoomImage> existing = await _catalog.ListImagesAsync(command.Kind, cancellationToken);
            if (command.Kind == ImageKind.RoomPhoto && existing.Count >= _settings.RoomPhotosMax)
            {
                return Result<RoomImageView>.Fail(new RuleViolation(
                    RuleCodes.TooManyImages,
                    $"Kuvia tilasta voi olla enintään {_settings.RoomPhotosMax}. Poista ensin jokin.",
                    new Dictionary<string, string> { ["enimmaismaara"] = _settings.RoomPhotosMax.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
            }

            if (command.Kind == ImageKind.FloorPlan)
            {
                foreach (RoomImage old in existing)
                {
                    _catalog.RemoveImage(old);
                }
            }

            _catalog.AddImage(image.Value, command.Data);
            return Result<RoomImageView>.Ok(RoomImageView.From(image.Value));
        }, cancellationToken);
    }
}
