namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö ilmoittaa rikkinäisestä pelipisteestä.
/// </summary>
/// <param name="StationCode">Pelipiste.</param>
/// <param name="Description">Kuvaus viasta.</param>
public sealed record ReportFaultCommand(string StationCode, string Description);
