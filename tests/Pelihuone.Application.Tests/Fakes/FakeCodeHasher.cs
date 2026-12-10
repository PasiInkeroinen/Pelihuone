using Pelihuone.Domain.Ports;
using System.Globalization;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Ennustettava tiivistäjä: tiiviste on näkyvästi eri kuin arvo, ja koodit ja tunnisteet juoksevat järjestyksessä.
/// </summary>
internal sealed class FakeCodeHasher : ICodeHasher
{
    private int _codes = 100_000;
    private int _tokens;

    /// <inheritdoc />
    public string Hash(string value) => $"tiiviste({value})";

    /// <inheritdoc />
    public string NewSessionToken() => $"istunto-{++_tokens}";

    /// <inheritdoc />
    public string NewLoginCode() => (++_codes).ToString(CultureInfo.InvariantCulture);
}
