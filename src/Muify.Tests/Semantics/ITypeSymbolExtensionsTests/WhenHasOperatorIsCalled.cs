namespace Muify.Semantics.ITypeSymbolExtensionsTests;

using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis;

public sealed class WhenHasOperatorIsCalled
{
    [Test]
    [Arguments("symbol")]
    [Arguments("metadataName")]
    [Arguments("operandType")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITypeSymbol symbol = missing == nameof(symbol) ? default! : Substitute.For<ITypeSymbol>();
        string metadataName = missing == nameof(metadataName) ? default! : "op_Equality";
        ITypeSymbol operandType = missing == nameof(operandType) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = symbol.HasOperator(metadataName, operandType));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankMetadataNameThenRejectsTheArgument(string metadataName, Type expected)
    {
        // Arrange
        ITypeSymbol symbol = Substitute.For<ITypeSymbol>();
        ITypeSymbol operandType = Substitute.For<ITypeSymbol>();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = symbol.HasOperator(metadataName, operandType));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(metadataName));
    }
}