namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenHasOptionsBaseIsCalled
{
    [Test]
    public async Task GivenMissingOptionsThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol options = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = options.HasOptionsBase());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(options));
    }
}