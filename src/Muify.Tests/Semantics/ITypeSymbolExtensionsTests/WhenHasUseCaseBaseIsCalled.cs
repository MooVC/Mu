namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenHasUseCaseBaseIsCalled
{
    [Test]
    public async Task GivenMissingRequestThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol request = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.HasUseCaseBase());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(request));
    }
}