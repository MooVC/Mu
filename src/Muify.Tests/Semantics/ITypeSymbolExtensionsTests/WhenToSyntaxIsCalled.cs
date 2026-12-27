namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenToSyntaxIsCalled
{
    [Test]
    public async Task GivenMissingTypeThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol type = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = type.ToSyntax());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }
}