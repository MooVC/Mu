namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenHasFactIsCalled
{
    [Test]
    public async Task GivenMissingRequestThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol request = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.HasFact());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(request));
    }
}