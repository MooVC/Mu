namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenHasConstructorsIsCalled
{
    [Test]
    public async Task GivenMissingTypeThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol type = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = type.HasConstructors());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }
}