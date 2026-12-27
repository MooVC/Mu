namespace Muify.Semantics.INamespaceSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetAllTypesIsCalled
{
    [Test]
    public async Task GivenMissingNamespaceThenIdentifiesTheArgument()
    {
        // Arrange
        INamespaceSymbol @namespace = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = @namespace.GetAllTypes());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("@namespace");
    }
}