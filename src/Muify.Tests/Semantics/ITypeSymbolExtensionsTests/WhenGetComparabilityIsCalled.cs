namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetComparabilityIsCalled
{
    [Test]
    [Arguments("symbol")]
    [Arguments("type")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<ITypeSymbol>();
        ITypeSymbol type = missing == nameof(type) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.GetComparability(type));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}