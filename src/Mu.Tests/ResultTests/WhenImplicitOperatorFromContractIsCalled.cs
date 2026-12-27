namespace Mu.ResultTests;

public sealed class WhenImplicitOperatorFromContractIsCalled
{
    [Test]
    public async Task GivenNullContractThenIdentifiesTheArgument()
    {
        // Arrange
        Result.Contract<string> contract = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Result<string>)contract);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(contract));
    }
}