using Pelihuone.Domain.Bookings;
using System.Reflection;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Arkkitehtuuritesti: Domain ei viittaa tietokantaan, HTTP:hen eikä muihin projekteihin (kiellot 3 ja 4).
/// </summary>
public sealed class ArchitectureTests
{
    /// <summary>Domainin viittauksissa on vain .NET:n perusosat.</summary>
    /// <param name="forbidden">Kielletyn kokoonpanon nimen alku.</param>
    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.Data.Sqlite")]
    [InlineData("Pelihuone.Application")]
    [InlineData("Pelihuone.Infrastructure")]
    [InlineData("Pelihuone.Api")]
    public void Viittaukset_Domain_EiKiellettyjaViittauksia(string forbidden)
    {
        AssemblyName[] references = typeof(Booking).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, reference => reference.Name is not null && reference.Name.StartsWith(forbidden, StringComparison.Ordinal));
    }

    /// <summary>Tapahtuman tyyppi on <c>RoomEvent</c>, ei <c>Event</c> (kielto 10).</summary>
    [Fact]
    public void Tyypit_Domain_EiEventNimista()
    {
        Assert.DoesNotContain(typeof(Booking).Assembly.GetTypes(), type => type.Name == "Event");
    }
}
