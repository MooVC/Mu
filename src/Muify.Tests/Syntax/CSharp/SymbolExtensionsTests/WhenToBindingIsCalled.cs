namespace Muify.Syntax.CSharp.SymbolExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenToBindingIsCalled
{
    [Test]
    public async Task GivenMissingSymbolThenIdentifiesTheArgument()
    {
        // Arrange
        Symbol symbol = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.ToBinding());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(symbol));
    }
}