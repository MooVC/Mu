namespace Mu.Modelling.Components.Syntax.CSharp.StructExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenDescribedAsIsCalled
{
    [Test]
    [Arguments("@struct")]
    [Arguments("description")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Struct @struct = missing == "@struct" ? default! : Struct.Undefined;
        Description description = missing == nameof(description) ? default! : Description.Undescribed;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => @struct.DescribedAs(description));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}