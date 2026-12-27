namespace Mu.Modelling.Syntax.CSharp.PropertyExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenDescribedAsIsCalled
{
    [Test]
    [Arguments("property")]
    [Arguments("description")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Property property = missing == nameof(property) ? default! : Property.Undefined;
        Description description = missing == nameof(description) ? default! : Description.Undescribed;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => property.DescribedAs(description));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}