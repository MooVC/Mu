namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetUnitIdentityIsCalled
{
    [Test]
    public async Task GivenMissingDefinitionThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol definition = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = definition.GetUnitIdentity());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(definition));
    }
}