namespace Pelihuone.Domain.Shared;

/// <summary>
/// Tulos, jolla on arvo: joko arvo tai sääntövirhe. Virheellistä arvoa ei voi luoda.
/// </summary>
/// <typeparam name="T">Onnistuneen tuloksen arvon tyyppi.</typeparam>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly RuleViolation? _violation;

    private Result(T? value, RuleViolation? violation)
    {
        _value = value;
        _violation = violation;
    }

    /// <summary>Tosi, kun mikään sääntö ei hylännyt.</summary>
    public bool IsSuccess => _violation is null;

    /// <summary>Tosi, kun sääntö hylkäsi.</summary>
    public bool IsFailure => _violation is not null;

    /// <summary>
    /// Onnistuneen tuloksen arvo. Luetaan vain, kun <see cref="IsSuccess"/> on tosi.
    /// </summary>
    /// <exception cref="InvalidOperationException">Sääntö hylkäsi, eikä arvoa ole.</exception>
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Hylätyllä tuloksella ei ole arvoa ({_violation!.Code}).");

    /// <summary>
    /// Hylänneen säännön virhe. Luetaan vain, kun <see cref="IsFailure"/> on tosi.
    /// </summary>
    /// <exception cref="InvalidOperationException">Tulos onnistui, eikä virhettä ole.</exception>
    public RuleViolation Violation => _violation ?? throw new InvalidOperationException("Onnistuneella tuloksella ei ole sääntövirhettä.");

    /// <summary>
    /// Palauttaa onnistuneen tuloksen.
    /// </summary>
    /// <param name="value">Arvo.</param>
    /// <returns>Onnistunut tulos.</returns>
    public static Result<T> Ok(T value) => new(value, null);

    /// <summary>
    /// Palauttaa hylätyn tuloksen.
    /// </summary>
    /// <param name="violation">Hylänneen säännön virhe.</param>
    /// <returns>Hylätty tulos.</returns>
    public static Result<T> Fail(RuleViolation violation) => new(default, violation);
}
