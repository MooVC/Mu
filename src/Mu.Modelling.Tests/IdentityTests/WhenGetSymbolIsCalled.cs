namespace Mu.Modelling.IdentityTests;

using MooVC.Syntax;

public sealed class WhenGetSymbolIsCalled
{
    [Test]
    public async Task GivenNullNamespaceThenThrowsWithResourceMessage()
    {
        // Arrange
        const string expectedMessage = "The namespace must be provided.";
        Qualifier @namespace = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Identity.Default.GetSymbol(@namespace));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("@namespace");
        _ = await Assert.That(error.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }
}