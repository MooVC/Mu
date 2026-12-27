namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenIsComparableToIsCalled
{
    [Test]
    [Arguments("symbol")]
    [Arguments("comparedType")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        INamedTypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<INamedTypeSymbol>();
        ITypeSymbol comparedType = missing == nameof(comparedType) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.IsComparableTo(comparedType));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}