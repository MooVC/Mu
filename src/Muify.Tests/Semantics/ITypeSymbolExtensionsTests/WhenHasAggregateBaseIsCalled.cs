namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenHasAggregateBaseIsCalled
{
    [Test]
    public async Task GivenMissingDefinitionThenIdentifiesTheArgument()
    {
        // Arrange
        ITypeSymbol definition = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = definition.HasAggregateBase());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(definition));
        _ = await Assert.That(error.Message).StartsWith(INamedTypeSymbolExtensions_Resources.HasAggregateBaseDefinitionRequired);
    }
}