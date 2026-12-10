using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Ports;

/// <summary>
/// Laiteistuntojen tallennus.
/// </summary>
public interface ISessionRepository
{
    /// <summary>
    /// Hakee istunnon istuntotunnisteen tiivisteellä (sääntö 23).
    /// </summary>
    /// <param name="tokenHash">Tiiviste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Istunto tai <c>null</c>.</returns>
    Task<DeviceSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Lisää istunnon.
    /// </summary>
    /// <param name="session">Istunto.</param>
    void Add(DeviceSession session);
}
