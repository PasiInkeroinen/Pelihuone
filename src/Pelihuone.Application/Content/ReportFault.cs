using Pelihuone.Application.Notifications;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Content;

/// <summary>
/// Ilmoita viasta (spec 009 kriteerit 12 ja 13; tilaus P3). Ei muuta pisteen tilaa; admin päättää huollosta (havainnot.md, X6).
/// Adminit saavat ilmoituksen (sääntö 27, spec 011).
/// </summary>
public sealed class ReportFault
{
    private readonly ICatalogRepository _catalog;
    private readonly IRoomRepository _rooms;
    private readonly IUserRepository _users;
    private readonly NotificationOutbox _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="catalog">Sisältö.</param>
    /// <param name="rooms">Pelipisteet.</param>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="outbox">Ilmoitusjono (sääntö 27).</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public ReportFault(ICatalogRepository catalog, IRoomRepository rooms, IUserRepository users, NotificationOutbox outbox, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _catalog = catalog;
        _rooms = rooms;
        _users = users;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Kirjaa vikailmoituksen.
    /// </summary>
    /// <param name="command">Piste ja kuvaus.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Ilmoitus tai sääntövirhe.</returns>
    public Task<Result<FaultReportView>> Execute(ReportFaultCommand command, CancellationToken cancellationToken)
    {
        Result<Guid> userId = Permissions.RequireUser(_currentUser);
        if (userId.IsFailure)
        {
            return Task.FromResult(Result<FaultReportView>.Fail(userId.Violation));
        }

        return _unitOfWork.RunAsync(async () =>
        {
            GamingStation? station = await _rooms.FindStationAsync(command.StationCode, cancellationToken);
            if (station is null || station.Status == StationStatus.Removed)
            {
                return Result<FaultReportView>.Fail(Permissions.NotFound($"Pelipistettä {command.StationCode} ei ole."));
            }

            Result<FaultReport> report = FaultReport.Create(station, userId.Value, command.Description, _clock.Now());
            if (report.IsFailure)
            {
                return Result<FaultReportView>.Fail(report.Violation);
            }

            _catalog.AddFaultReport(report.Value);
            User? user = await _users.FindByIdAsync(userId.Value, cancellationToken);
            await _outbox.FaultReportedAsync(report.Value, user?.DisplayName, report.Value.CreatedAt, cancellationToken);
            return Result<FaultReportView>.Ok(new FaultReportView(report.Value.Id, report.Value.StationCode, report.Value.Description, user?.DisplayName, report.Value.CreatedAt));
        }, cancellationToken);
    }
}
