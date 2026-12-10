namespace Pelihuone.Application.Settings;

/// <summary>
/// Pyyntö merkitä poikkeuspäivä. Ilman aikoja päivä on suljettu.
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Opens">Avausaika tai <c>null</c>.</param>
/// <param name="Closes">Sulkemisaika tai <c>null</c>.</param>
public sealed record SetOpeningExceptionCommand(DateOnly Day, TimeOnly? Opens, TimeOnly? Closes);
