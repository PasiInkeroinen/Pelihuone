using Pelihuone.Domain.Ports;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Pelihuone.Infrastructure.Auth;

/// <summary>
/// SHA-256-tiiviste suolalla ja <see cref="RandomNumberGenerator"/> istuntotunnisteelle (arkkitehtuuri.md, Teknologiat; ADR 0003).
/// Suola tulee konfiguraatiosta (<c>dotnet user-secrets</c>), ei koodista.
/// </summary>
public sealed class Sha256CodeHasher : ICodeHasher
{
    // Istuntotunnisteen pituus tavuina (arkkitehtuuri.md, Teknologiat).
    private const int TokenBytes = 32;

    private readonly byte[] _salt;

    /// <summary>
    /// Luo tiivistäjän.
    /// </summary>
    /// <param name="salt">Suola, vähintään 16 merkkiä.</param>
    public Sha256CodeHasher(string salt)
    {
        if (string.IsNullOrWhiteSpace(salt) || salt.Length < 16)
        {
            throw new ArgumentException("Tiivisteen suolan pitää olla vähintään 16 merkkiä.", nameof(salt));
        }

        _salt = Encoding.UTF8.GetBytes(salt);
    }

    /// <inheritdoc />
    public string Hash(string value)
    {
        byte[] input = [.. _salt, .. Encoding.UTF8.GetBytes(value)];
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    /// <inheritdoc />
    public string NewSessionToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

    /// <inheritdoc />
    public string NewLoginCode() =>
        RandomNumberGenerator.GetInt32(0, LoginCodeUpperBound).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);

    // Kuusinumeroinen koodi: 000000–999999 (ADR 0003).
    private const int LoginCodeUpperBound = 1_000_000;
}
