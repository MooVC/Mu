namespace Mu.Modelling.Syntax.CSharp.ClassExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenDescribedAsIsCalled
{
    [Test]
    [Arguments("@class")]
    [Arguments("description")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Class @class = missing == "@class" ? default! : Class.Undefined;
        Description description = missing == nameof(description) ? default! : Description.Undescribed;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => @class.DescribedAs(description));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}