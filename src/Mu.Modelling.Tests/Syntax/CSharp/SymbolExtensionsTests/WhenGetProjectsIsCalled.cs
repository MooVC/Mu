namespace Mu.Modelling.Syntax.CSharp.SymbolExtensionsTests;

using Light.GuardClauses.Exceptions;
using MooVC.Syntax;
using MooVC.Syntax.CSharp;

public sealed class WhenGetProjectsIsCalled
{
    private const string AreaNameValue = "Area";
    private const string CompanyNameValue = "Company";
    private const string ModelNameValue = "Model";
    private const string UnitNameValue = "Current";

    [Test]
    public async Task GivenMissingSymbolThenRejectsTheItem()
    {
        // Arrange
        Symbol[] symbols = [default!];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => symbols.GetProjects(CompanyNameValue, ModelNameValue));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("symbol");
    }

    [Test]
    [Arguments("symbols")]
    [Arguments("company")]
    [Arguments("names")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Symbol[] symbols = missing == nameof(symbols) ? default! : [];
        Name company = missing == nameof(company) ? default! : (Name)CompanyNameValue;
        Name[] names = missing == nameof(names) ? default! : [ModelNameValue];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => symbols.GetProjects(company, names));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments(CompanyNameValue, "Company.Model.Area.Other")]
    [Arguments("", "Model.Area.Other")]
    public async Task GivenCompanyAndModelNamesThenUnitDependenciesUseTheCorrectOffsets(string company, string expected)
    {
        // Arrange
        Symbol[] symbols = [(Name: "Value", Qualifier: expected)];
        Name companyName = company;
        Qualifier[] projects = [expected];

        // Act
        IEnumerable<Qualifier> result = symbols.GetProjects(companyName, ModelNameValue, AreaNameValue, UnitNameValue);

        // Assert
        _ = await Assert.That(result).IsEquivalentTo(projects);
    }

    [Test]
    public async Task GivenNullModelNameThenRejectsTheNames()
    {
        // Arrange
        Symbol[] symbols = [];
        Name[] names = [default!];

        // Act
        ExistingItemException error = Assert.Throws<ExistingItemException>(() => symbols.GetProjects(CompanyNameValue, names));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(names));
    }

    [Test]
    public async Task GivenNoModelNameThenNoDependenciesAreReturned()
    {
        // Arrange
        Symbol[] symbols = [(Name: "Value", Qualifier: "Company.Model.Extra.One.Area.Other")];

        // Act
        IEnumerable<Qualifier> result = symbols.GetProjects(CompanyNameValue);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}