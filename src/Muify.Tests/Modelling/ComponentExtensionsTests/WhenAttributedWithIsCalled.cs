namespace Muify.Modelling.ComponentExtensionsTests;

using Microsoft.CodeAnalysis;
using Mu.Modelling;

public sealed class WhenAttributedWithIsCalled
{
    [Test]
    [Arguments("component")]
    [Arguments("properties")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Component component = missing == nameof(component) ? default! : Component.Undefined;
        IEnumerable<IPropertySymbol> properties = missing == nameof(properties) ? default! : [];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = component.AttributedWith(properties));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}