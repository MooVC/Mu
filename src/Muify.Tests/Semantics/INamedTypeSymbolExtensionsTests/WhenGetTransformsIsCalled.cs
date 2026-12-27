namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetTransformsIsCalled
{
    [Test]
    public async Task GivenMissingRequestThenIdentifiesTheArgument()
    {
        // Arrange
        INamedTypeSymbol request = default!;
        ITypeSymbol aggregate = Substitute.For<ITypeSymbol>();
        ITypeSymbol fact = Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.GetTransforms(aggregate, fact));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(request));
    }
}