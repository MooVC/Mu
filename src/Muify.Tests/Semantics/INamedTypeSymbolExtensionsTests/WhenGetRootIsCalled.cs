namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetRootIsCalled
{
    [Test]
    public async Task GivenMissingRequestThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol request = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.GetRoot(Substitute.For<ITypeSymbol>()));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(request));
    }
}