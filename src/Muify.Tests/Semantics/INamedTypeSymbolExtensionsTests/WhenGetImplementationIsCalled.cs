namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis;

public sealed class WhenGetImplementationIsCalled
{
    [Test]
    [Arguments("request")]
    [Arguments("metadataName")]
    [Arguments("qualifier")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        INamedTypeSymbol request = missing == nameof(request) ? default! : Substitute.For<INamedTypeSymbol>();
        string metadataName = missing == nameof(metadataName) ? default! : "IHandler";
        string qualifier = missing == nameof(qualifier) ? default! : "Mu.Communications.Mediation";

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.GetImplementation(metadataName, qualifier));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankMetadataNameThenRejectsTheArgument(string metadataName, Type expected)
    {
        // Arrange
        INamedTypeSymbol request = Substitute.For<INamedTypeSymbol>();
        const string qualifier = "Mu.Communications.Mediation";

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = request.GetImplementation(metadataName, qualifier));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(metadataName));
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankQualifierThenRejectsTheArgument(string qualifier, Type expected)
    {
        // Arrange
        INamedTypeSymbol request = Substitute.For<INamedTypeSymbol>();
        const string metadataName = "IHandler";

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = request.GetImplementation(metadataName, qualifier));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(qualifier));
    }
}