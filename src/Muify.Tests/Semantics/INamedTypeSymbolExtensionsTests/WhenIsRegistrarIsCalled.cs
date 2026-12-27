namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenIsRegistrarIsCalled
{
    [Test]
    public async Task GivenMissingTypeThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol type = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = type.IsRegistrar());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }
}