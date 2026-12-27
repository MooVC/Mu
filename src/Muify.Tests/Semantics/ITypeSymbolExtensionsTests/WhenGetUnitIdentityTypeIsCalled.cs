namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetUnitIdentityTypeIsCalled
{
    [Test]
    public async Task GivenMissingDefinitionThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol definition = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = definition.GetUnitIdentityType());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(definition));
    }
}