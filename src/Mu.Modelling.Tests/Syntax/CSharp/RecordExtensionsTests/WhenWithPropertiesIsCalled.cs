namespace Mu.Modelling.Syntax.CSharp.RecordExtensionsTests;

using Record = MooVC.Syntax.CSharp.Record;

public sealed class WhenWithPropertiesIsCalled
{
    [Test]
    [Arguments("record")]
    [Arguments("parameters")]
    public async Task GivenMissingArgumentWithParametersThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Record record = missing == nameof(record) ? default! : Record.Undefined;
        Parameter[] parameters = missing == nameof(parameters) ? default! : [Parameter.Undefined];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => record.WithProperties(parameters));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNullParameterInCollectionThenRejectsTheItem()
    {
        // Arrange
        Parameter[] parameters = [Parameter.Undefined, default!];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Record.Undefined.WithProperties(parameters));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("parameter");
    }
}