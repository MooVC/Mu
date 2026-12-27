namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenCatalogValueIsCalled
{
    [Test]
    public async Task GivenMissingValueThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol value = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = value.CatalogValue());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(value));
    }
}