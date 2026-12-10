using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Sähköpostiosoitteen testit: muoto, domain (sääntö 22) ja piilotus (kielto 8).
/// </summary>
public sealed class EmailTests
{
    /// <summary>Osoite tallentuu pienillä kirjaimilla, ja domain erotetaan.</summary>
    [Fact]
    public void Luo_Kelvollinen_PienetKirjaimetJaDomain()
    {
        Email email = Email.Create(" Opiskelija123@Edu.Example.Test ").Value;

        Assert.Equal("opiskelija123@edu.example.test", email.Value);
        Assert.Equal("edu.example.test", email.Domain);
    }

    /// <summary>Rikkinäinen osoite hylätään.</summary>
    /// <param name="value">Osoite.</param>
    [Theory]
    [InlineData("")]
    [InlineData("opiskelija")]
    [InlineData("@example.test")]
    [InlineData("a@@example.test")]
    [InlineData("a@example")]
    [InlineData("a b@example.test")]
    public void Luo_Rikkinainen_HylkaaVirheellinenArvo(string value)
    {
        Result<Email> email = Email.Create(value);

        Assert.Equal(RuleCodes.InvalidValue, email.Violation.Code);
        Assert.DoesNotContain(value.Trim().Length > 0 ? value.Trim() : "@@@", email.Violation.Message);
    }

    /// <summary>Osoite ei päädy tekstiksi vahingossa (lokiin tai viestiin).</summary>
    [Fact]
    public void Tekstiksi_Osoite_Piilotettu()
    {
        // spec 001 kriteeri 50
        Email email = Email.Create("opiskelija123@example.test").Value;

        Assert.DoesNotContain("@", email.ToString());
    }
}
