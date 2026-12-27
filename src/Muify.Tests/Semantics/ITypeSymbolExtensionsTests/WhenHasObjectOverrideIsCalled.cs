namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis;

public sealed class WhenHasObjectOverrideIsCalled
{
    [Test]
    [Arguments("symbol")]
    [Arguments("name")]
    [Arguments("parameters")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<ITypeSymbol>();
        string name = missing == nameof(name) ? default! : nameof(object.Equals);
        SpecialType[] parameters = missing == nameof(parameters) ? default! : [SpecialType.System_Object];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = symbol.HasObjectOverride(name, SpecialType.System_Boolean, parameters));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankNameThenRejectsTheArgument(string name, Type expected)
    {
        // Arrange
        ITypeSymbol symbol = Substitute.For<ITypeSymbol>();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = symbol.HasObjectOverride(name, SpecialType.System_Boolean, SpecialType.System_Object));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
    }
}