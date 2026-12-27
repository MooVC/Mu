namespace Muify.Semantics.IPropertySymbolArrayExtensionsTests;

using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis;

public sealed class WhenGetIdentityIsCalled
{
    [Test]
    public async Task GivenMissingPropertiesThenIdentifiesTheArgument()
    {
        // Arrange
        IPropertySymbol[] properties = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = properties.GetIdentity(out _));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(properties));
    }

    [Test]
    public async Task GivenNullElementThenIdentifiesTheArray()
    {
        // Arrange
        IPropertySymbol[] properties = [Substitute.For<IPropertySymbol>(), default!];

        // Act
        ExistingItemException error = Assert.Throws<ExistingItemException>(() => _ = properties.GetIdentity(out _));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(properties));
    }
}