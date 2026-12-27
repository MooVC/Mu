namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetCharacteristicsIsCalled
{
    [Test]
    public async Task GivenMissingSymbolThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol symbol = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.GetCharacteristics());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(symbol));
    }
}