namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenHasCompareToIsCalled
{
    [Test]
    [Arguments("symbol")]
    [Arguments("parameterType")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<ITypeSymbol>();
        ITypeSymbol parameterType = missing == nameof(parameterType) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.HasCompareTo(parameterType));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}