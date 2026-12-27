namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenIsBinderIsCalled
{
    [Test]
    public async Task GivenMissingTypeThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol type = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = type.IsBinder());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }
}