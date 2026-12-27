namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetFeatureBaseIsCalled
{
    [Test]
    public async Task GivenMissingRequestThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol request = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.GetFeatureBase());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(request));
    }
}