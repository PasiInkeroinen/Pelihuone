using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö vaihtaa ilmoitusten kieli.
/// </summary>
/// <param name="Language">Kieli.</param>
public sealed record SetLanguageCommand(Language Language);
