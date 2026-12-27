namespace Mu.Modelling.Components.Syntax.CSharp.RecordExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenWithParameterGuardsIsCalled
{
    [Test]
    public async Task GivenNullRecordThenIdentifiesTheArgument()
    {
        // Arrange
        Record record = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => record.WithParameterGuards());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(record));
    }
}