namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenCatalogEntityIsCalled
{
    [Test]
    public async Task GivenMissingEntityThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol entity = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = entity.CatalogEntity());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(entity));
    }
}