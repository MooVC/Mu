namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetOptionsIsCalled
{
    [Test]
    public async Task GivenMissingRequestThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol request = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.GetOptions());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(request));
    }
}