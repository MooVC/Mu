namespace Muify.Syntax.CSharp.AttributeExtensionsTests;

using Microsoft.CodeAnalysis;
using Attribute = Mu.Modelling.Attribute;

public sealed class WhenFromIsCalled
{
    [Test]
    [Arguments("attribute")]
    [Arguments("property")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Attribute attribute = missing == nameof(attribute) ? default! : Attribute.Undefined;
        IPropertySymbol property = missing == nameof(property) ? default! : Substitute.For<IPropertySymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = attribute.From(property));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}