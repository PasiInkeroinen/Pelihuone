namespace Pelihuone.Application.Content;

/// <summary>
/// Pelitoive. Toivoja näkyy vain näyttönimenä (sääntö 25).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Title">Toivottu peli.</param>
/// <param name="Reason">Perustelu.</param>
/// <param name="RequesterDisplayName">Toivojan näyttönimi.</param>
/// <param name="CreatedAt">Luontihetki.</param>
public sealed record GameRequestView(Guid Id, string Title, string Reason, string? RequesterDisplayName, DateTimeOffset CreatedAt);
