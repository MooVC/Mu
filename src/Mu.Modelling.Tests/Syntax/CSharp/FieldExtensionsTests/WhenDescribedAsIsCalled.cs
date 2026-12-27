namespace Mu.Modelling.Syntax.CSharp.FieldExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenDescribedAsIsCalled
{
    [Test]
    [Arguments("field")]
    [Arguments("description")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Field field = missing == nameof(field) ? default! : Field.Undefined;
        Description description = missing == nameof(description) ? default! : Description.Undescribed;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => field.DescribedAs(description));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}