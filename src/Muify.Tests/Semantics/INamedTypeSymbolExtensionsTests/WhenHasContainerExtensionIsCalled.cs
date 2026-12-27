namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis;

public sealed class WhenHasContainerExtensionIsCalled
{
    [Test]
    public async Task GivenMissingNameThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol extensions = Substitute.For<INamedTypeSymbol>();
        string name = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = extensions.HasContainerExtension(name));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankNameThenRejectsTheArgument(string name, Type expected)
    {
        // Arrange
        INamedTypeSymbol extensions = Substitute.For<INamedTypeSymbol>();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = extensions.HasContainerExtension(name));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
    }
}