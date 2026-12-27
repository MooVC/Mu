namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetPropertiesIsCalled
{
    [Test]
    public async Task GivenMissingSymbolThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol symbol = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.GetProperties());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(symbol));
    }

    [Test]
    [Arguments("symbol")]
    [Arguments("predicate")]
    public async Task GivenMissingArgumentWithFilterThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<ITypeSymbol>();
        Func<IPropertySymbol, bool> predicate = missing == nameof(predicate) ? default! : _ => true;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.GetProperties(predicate));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}