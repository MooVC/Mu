namespace Mu.Modelling.Syntax.CSharp.RecordExtensionsTests;

using Record = MooVC.Syntax.CSharp.Record;

public sealed class WhenWithParametersIsCalled
{
    [Test]
    [Arguments("record")]
    [Arguments("attributes")]
    public async Task GivenMissingArgumentWithAttributesThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Record record = missing == nameof(record) ? default! : Record.Undefined;
        Attribute[] attributes = missing == nameof(attributes) ? default! : [Attribute.Undefined];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => record.WithParameters(attributes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNullAttributeInCollectionThenRejectsTheItem()
    {
        // Arrange
        Attribute[] attributes = [Attribute.Undefined, default!];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Record.Undefined.WithParameters(attributes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("attribute");
    }

    [Test]
    [Arguments("record")]
    [Arguments("parameters")]
    public async Task GivenMissingArgumentWithParametersThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Record record = missing == nameof(record) ? default! : Record.Undefined;
        Parameter[] parameters = missing == nameof(parameters) ? default! : [Parameter.Undefined];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => record.WithParameters(parameters));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNullParameterInCollectionThenRejectsTheItem()
    {
        // Arrange
        Parameter[] parameters = [Parameter.Undefined, default!];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Record.Undefined.WithParameters(parameters));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("parameter");
    }

    [Test]
    [Arguments("record")]
    [Arguments("results")]
    public async Task GivenMissingArgumentWithResultsThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Record record = missing == nameof(record) ? default! : Record.Undefined;
        Result[] results = missing == nameof(results) ? default! : [Result.Undefined];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => record.WithParameters(results));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNullResultInCollectionThenRejectsTheItem()
    {
        // Arrange
        Result[] results = [Result.Undefined, default!];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Record.Undefined.WithParameters(results));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("result");
    }
}