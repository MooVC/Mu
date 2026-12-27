namespace Muify.Modelling.ResultExtensionsTests;

using Microsoft.CodeAnalysis;
using Result = Mu.Modelling.Result;

public sealed class WhenOfTypeIsCalled
{
    [Test]
    [Arguments("result")]
    [Arguments("type")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Result result = missing == nameof(result) ? default! : Result.Undefined;
        ITypeSymbol type = missing == nameof(type) ? default! : Substitute.For<ITypeSymbol>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = result.OfType(type));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}