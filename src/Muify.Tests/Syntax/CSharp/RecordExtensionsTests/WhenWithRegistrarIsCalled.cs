namespace Muify.Syntax.CSharp.RecordExtensionsTests;

using MooVC.Syntax;
using MooVC.Syntax.CSharp;

public sealed class WhenWithRegistrarIsCalled
{
    [Test]
    [Arguments("record")]
    [Arguments("body")]
    [Arguments("name")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Record record = missing == nameof(record) ? default! : Record.Undefined;
        Snippet body = missing == nameof(body) ? default! : Snippet.Empty;
        Name name = missing == nameof(name) ? default! : (Name)"Sample";

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = record.WithRegistrar(body, name));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}