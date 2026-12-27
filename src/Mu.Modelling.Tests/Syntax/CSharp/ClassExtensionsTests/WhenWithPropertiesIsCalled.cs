namespace Mu.Modelling.Syntax.CSharp.ClassExtensionsTests;

using Class = MooVC.Syntax.CSharp.Class;

public sealed class WhenWithPropertiesIsCalled
{
    [Test]
    [Arguments("@class")]
    [Arguments("attributes")]
    public async Task GivenMissingArgumentWithAttributesThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Class @class = missing == "@class" ? default! : Class.Undefined;
        Attribute[] attributes = missing == nameof(attributes) ? default! : [Attribute.Undefined];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => @class.WithProperties(attributes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNullAttributeInCollectionThenRejectsTheItem()
    {
        // Arrange
        Attribute[] attributes = [Attribute.Undefined, default!];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Class.Undefined.WithProperties(attributes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("attribute");
    }
}