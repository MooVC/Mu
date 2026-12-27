namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenAllocatorIsCalled
{
    [Test]
    [Arguments("definition")]
    [Arguments("assembly")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol definition = missing == nameof(definition) ? default! : Substitute.For<ITypeSymbol>();
        IAssemblySymbol assembly = missing == nameof(assembly) ? default! : Substitute.For<IAssemblySymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = definition.Allocator(assembly));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}