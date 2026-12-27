namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenCatalogReferenceIsCalled
{
    [Test]
    [Arguments("type")]
    [Arguments("assembly")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol type = missing == nameof(type) ? default! : Substitute.For<ITypeSymbol>();
        IAssemblySymbol assembly = missing == nameof(assembly) ? default! : Substitute.For<IAssemblySymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = type.CatalogReference(assembly));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}