namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenIsAllocatorIsCalled
{
    [Test]
    public async Task GivenMissingTypeThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol type = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = type.IsAllocator(Substitute.For<ITypeSymbol>()));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }
}