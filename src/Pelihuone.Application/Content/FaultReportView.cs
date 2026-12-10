namespace Pelihuone.Application.Content;

/// <summary>
/// Vikailmoitus. Ilmoittaja näkyy vain näyttönimenä (sääntö 25).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="StationCode">Pelipiste.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="ReporterDisplayName">Ilmoittajan näyttönimi.</param>
/// <param name="CreatedAt">Luontihetki.</param>
public sealed record FaultReportView(Guid Id, string StationCode, string Description, string? ReporterDisplayName, DateTimeOffset CreatedAt);
