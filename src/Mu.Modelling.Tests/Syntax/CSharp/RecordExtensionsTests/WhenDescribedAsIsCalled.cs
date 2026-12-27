namespace Mu.Modelling.Syntax.CSharp.RecordExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenDescribedAsIsCalled
{
    [Test]
    [Arguments("record")]
    [Arguments("description")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Record record = missing == nameof(record) ? default! : Record.Undefined;
        Description description = missing == nameof(description) ? default! : Description.Undescribed;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => record.DescribedAs(description));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}