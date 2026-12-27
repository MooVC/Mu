namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenHasImplicitConversionToIsCalled
{
    [Test]
    [Arguments("symbol")]
    [Arguments("targetType")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<ITypeSymbol>();
        ITypeSymbol targetType = missing == nameof(targetType) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.HasImplicitConversionTo(targetType));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}