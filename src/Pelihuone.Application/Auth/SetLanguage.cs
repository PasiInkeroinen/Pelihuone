using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Vaihda ilmoitusten kieli (spec 011 kriteeri 14). Toteuttaa säännön 31.
/// </summary>
public sealed class SetLanguage
{
    private readonly IUserRepository _users;
    private readonly IRoomRepository _rooms;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="rooms">Huoneen säännöt näkymää varten.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public SetLanguage(IUserRepository users, IRoomRepository rooms, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _users = users;
        _rooms = rooms;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Vaihtaa oman kielen.
    /// </summary>
    /// <param name="command">Kieli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Oma tili tai sääntövirhe.</returns>
    public Task<Result<OwnAccountView>> Execute(SetLanguageCommand command, CancellationToken cancellationToken) =>
        OwnAccountChange.RunAsync(_users, _rooms, _unitOfWork, _currentUser, user => user.SetLanguage(command.Language), cancellationToken);
}
