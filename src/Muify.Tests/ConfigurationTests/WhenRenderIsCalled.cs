namespace Muify.ConfigurationTests;

using MooVC.Syntax.CSharp;

public sealed class WhenRenderIsCalled
{
    [Test]
    public async Task GivenMissingSymbolThenIdentifiesTheArgument()
    {
        // Arrange
        Symbol symbol = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = Configuration.Render(symbol));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(symbol));
    }
}