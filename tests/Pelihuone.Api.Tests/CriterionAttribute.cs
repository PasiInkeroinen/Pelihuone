namespace Pelihuone.Api.Tests;

/// <summary>
/// Specin hyväksymiskriteerin numero. API-testit ajetaan kriteerinumeron järjestyksessä (arkkitehtuuri.md, Testit).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CriterionAttribute : Attribute
{
    /// <summary>
    /// Merkitsee testin kriteeriksi.
    /// </summary>
    /// <param name="number">Kriteerin numero specissä.</param>
    public CriterionAttribute(int number)
    {
        Number = number;
    }

    /// <summary>Kriteerin numero.</summary>
    public int Number { get; }
}
