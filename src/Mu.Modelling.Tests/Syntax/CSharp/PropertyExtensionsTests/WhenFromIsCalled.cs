namespace Mu.Modelling.Syntax.CSharp.PropertyExtensionsTests;

using Declaration = MooVC.Syntax.CSharp.Property;

public sealed class WhenFromIsCalled
{
    [Test]
    [Arguments("property")]
    [Arguments("attribute")]
    public async Task GivenMissingArgumentWithAttributeThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Declaration property = missing == nameof(property) ? default! : Declaration.Undefined;
        Attribute attribute = missing == nameof(attribute) ? default! : Attribute.Undefined;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => property.From(attribute));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("property")]
    [Arguments("parameter")]
    public async Task GivenMissingArgumentWithParameterThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Declaration property = missing == nameof(property) ? default! : Declaration.Undefined;
        Parameter parameter = missing == nameof(parameter) ? default! : Parameter.Undefined;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => property.From(parameter));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}