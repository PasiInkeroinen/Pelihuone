namespace Pelihuone.Domain.Shared;

/// <summary>
/// Tulos ilman arvoa: joko onnistui tai sääntö hylkäsi sen.
/// </summary>
public sealed class Result
{
    private static readonly Result _success = new(null);
    private readonly RuleViolation? _violation;

    private Result(RuleViolation? violation)
    {
        _violation = violation;
    }

    /// <summary>Tosi, kun mikään sääntö ei hylännyt.</summary>
    public bool IsSuccess => _violation is null;

    /// <summary>Tosi, kun sääntö hylkäsi.</summary>
    public bool IsFailure => _violation is not null;

    /// <summary>
    /// Hylänneen säännön virhe. Luetaan vain, kun <see cref="IsFailure"/> on tosi.
    /// </summary>
    /// <exception cref="InvalidOperationException">Tulos onnistui, eikä virhettä ole.</exception>
    public RuleViolation Violation => _violation ?? throw new InvalidOperationException("Onnistuneella tuloksella ei ole sääntövirhettä.");

    /// <summary>
    /// Palauttaa onnistuneen tuloksen.
    /// </summary>
    /// <returns>Onnistunut tulos.</returns>
    public static Result Ok() => _success;

    /// <summary>
    /// Palauttaa hylätyn tuloksen.
    /// </summary>
    /// <param name="violation">Hylänneen säännön virhe.</param>
    /// <returns>Hylätty tulos.</returns>
    public static Result Fail(RuleViolation violation) => new(violation);
}
