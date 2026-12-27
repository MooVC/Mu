namespace Muify.Modelling.AttributeExtensionsTests;

using Microsoft.CodeAnalysis;
using Attribute = Mu.Modelling.Attribute;

public sealed class WhenOfTypeIsCalled
{
    [Test]
    [Arguments("attribute")]
    [Arguments("type")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Attribute attribute = missing == nameof(attribute) ? default! : Attribute.Undefined;
        ITypeSymbol type = missing == nameof(type) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = attribute.OfType(type));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}