namespace Mu.Modelling.Syntax.CSharp.StructExtensionsTests;

using Struct = MooVC.Syntax.CSharp.Struct;

public sealed class WhenWithPropertiesIsCalled
{
    [Test]
    [Arguments("@struct")]
    [Arguments("attributes")]
    public async Task GivenMissingArgumentWithAttributesThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Struct @struct = missing == "@struct" ? default! : Struct.Undefined;
        Attribute[] attributes = missing == nameof(attributes) ? default! : [Attribute.Undefined];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => @struct.WithProperties(attributes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNullAttributeInCollectionThenRejectsTheItem()
    {
        // Arrange
        Attribute[] attributes = [Attribute.Undefined, default!];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Struct.Undefined.WithProperties(attributes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("parameter");
    }
}