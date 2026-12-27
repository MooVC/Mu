namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenImplementsComparableToIsCalled
{
    [Test]
    [Arguments("symbol")]
    [Arguments("comparedType")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<ITypeSymbol>();
        ITypeSymbol comparedType = missing == nameof(comparedType) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.ImplementsComparableTo(comparedType));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}