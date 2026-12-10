using Pelihuone.Application.Bookings;
using System.Reflection;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Arkkitehtuuritesti: Application viittaa vain Domainiin (arkkitehtuuri.md, Suunta; kiellot 3 ja 13).
/// </summary>
public sealed class ArchitectureTests
{
    /// <summary>Applicationin viittauksissa ei ole tietokantaa, HTTP:tä, Infrastructurea, API:a eikä kiellettyjä kirjastoja.</summary>
    /// <param name="forbidden">Kielletyn kokoonpanon nimen alku.</param>
    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.Data.Sqlite")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Pelihuone.Infrastructure")]
    [InlineData("Pelihuone.Api")]
    [InlineData("MediatR")]
    [InlineData("AutoMapper")]
    [InlineData("FluentValidation")]
    public void Viittaukset_Application_EiKiellettyjaViittauksia(string forbidden)
    {
        AssemblyName[] references = typeof(BookStation).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, reference => reference.Name is not null && reference.Name.StartsWith(forbidden, StringComparison.Ordinal));
    }
}
