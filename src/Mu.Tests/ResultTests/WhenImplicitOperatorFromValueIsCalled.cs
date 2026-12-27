namespace Mu.ResultTests;

using Mu.Testing;

public sealed class WhenImplicitOperatorFromValueIsCalled
{
    [Test]
    public async Task GivenZeroThenReturnsSuccessfulResult()
    {
        // Arrange
        const int value = 0;

        // Act
        Result<int> result = value;

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsTrue();
        _ = await Assert.That(result.Value).IsEqualTo(value);
    }

    [Test]
    public async Task GivenNullValueThenIdentifiesTheArgument()
    {
        // Arrange
        string value = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Result<string>)value);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(value));
    }

    [Test]
    public async Task GivenValueThenReturnsSuccessfulResult()
    {
        // Arrange
        string value = TestData.ResultValue;

        // Act
        Result<string> result = value;

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsTrue();
        _ = await Assert.That(result.Value).IsEqualTo(value);
    }
}