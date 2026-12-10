using Xunit.Abstractions;
using Xunit.Sdk;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Järjestää testit <see cref="CriterionAttribute"/>-numeron mukaan, jotta <c>dotnet test --filter Spec001</c> ajaa kriteerit 1…50 järjestyksessä.
/// </summary>
public sealed class CriterionOrderer : ITestCaseOrderer
{
    /// <summary>Järjestäjän tyypin nimi <c>TestCaseOrderer</c>-attribuuttia varten.</summary>
    public const string TypeName = "Pelihuone.Api.Tests.CriterionOrderer";

    /// <summary>Järjestäjän kokoonpano <c>TestCaseOrderer</c>-attribuuttia varten.</summary>
    public const string AssemblyName = "Pelihuone.Api.Tests";

    /// <inheritdoc />
    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase =>
        testCases.OrderBy(testCase => Number(testCase)).ThenBy(testCase => testCase.TestMethod.Method.Name, StringComparer.Ordinal);

    private static int Number(ITestCase testCase)
    {
        IAttributeInfo? criterion = testCase.TestMethod.Method.GetCustomAttributes(typeof(CriterionAttribute).AssemblyQualifiedName).FirstOrDefault();
        return criterion?.GetConstructorArguments().OfType<int>().FirstOrDefault() ?? int.MaxValue;
    }
}
