using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Content;

/// <summary>
/// Julkaise huoneen säännöistä uusi versio (spec 009 kriteerit 2–4). Sääntö 24: käyttäjät hyväksyvät uuden version ennen seuraavaa varausta.
/// </summary>
public sealed class UpdateGuidelines
{
    private readonly IRoomRepository _rooms;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="rooms">Huoneen säännöt.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public UpdateGuidelines(IRoomRepository rooms, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Julkaisee uuden version.
    /// </summary>
    /// <param name="command">Teksti, sijainti ja Discord-linkki.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Uusi versio tai sääntövirhe.</returns>
    public Task<Result<GuidelinesView>> Execute(UpdateGuidelinesCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(Result<GuidelinesView>.Fail(adminId.Violation));
        }

        Uri? discord = null;
        if (!string.IsNullOrWhiteSpace(command.DiscordLink) && !Uri.TryCreate(command.DiscordLink.Trim(), UriKind.Absolute, out discord))
        {
            return Task.FromResult(Result<GuidelinesView>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Discord-linkin pitää olla https-osoite.")));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            RoomGuidelines? current = await _rooms.FindCurrentGuidelinesAsync(cancellationToken);
            Result<RoomGuidelines> next = current is null
                ? RoomGuidelines.Create(command.Text, command.Location, discord, _clock.Now())
                : current.Revise(command.Text, command.Location, discord, _clock.Now());
            if (next.IsFailure)
            {
                return Result<GuidelinesView>.Fail(next.Violation);
            }

            _rooms.AddGuidelines(next.Value);
            return Result<GuidelinesView>.Ok(GuidelinesView.From(next.Value));
        }, cancellationToken);
    }
}
