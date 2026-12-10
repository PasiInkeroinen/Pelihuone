using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Poista esto (spec 008 kriteeri 19). Eston perumat varaukset eivät palaa voimaan.
/// </summary>
public sealed class LiftSuspension
{
    private readonly ISuspensionRepository _suspensions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="suspensions">Estot.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public LiftSuspension(ISuspensionRepository suspensions, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _suspensions = suspensions;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Poistaa eston.
    /// </summary>
    /// <param name="command">Eston tunniste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Eston tunniste tai sääntövirhe.</returns>
    public Task<Result<Guid>> Execute(LiftSuspensionCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Task.FromResult(adminId);
        }

        return _unitOfWork.RunAsync(async () =>
        {
            Suspension? suspension = await _suspensions.FindByIdAsync(command.SuspensionId, cancellationToken);
            if (suspension is null)
            {
                return Result<Guid>.Fail(Permissions.NotFound("Estoa ei ole."));
            }

            Result lifted = suspension.Lift(_clock.Now());
            return lifted.IsFailure ? Result<Guid>.Fail(lifted.Violation) : Result<Guid>.Ok(suspension.Id);
        }, cancellationToken);
    }
}
