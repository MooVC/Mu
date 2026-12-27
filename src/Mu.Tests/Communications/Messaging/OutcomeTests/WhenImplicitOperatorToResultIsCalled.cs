namespace Mu.Communications.Messaging.OutcomeTests;

using Mu.Testing;

public sealed class WhenImplicitOperatorToResultIsCalled
{
    [Test]
    public async Task GivenNullResponseThenIdentifiesTheArgument()
    {
        // Arrange
        Outcome<string> response = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Result<string>)response);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(response));
    }

    [Test]
    public async Task GivenOutcomeThenReturnsResult()
    {
        // Arrange
        Result<string> value = TestData.ResultValue;
        var subject = new Outcome<string>(TestData.CreateLedger(), TestData.PreparedAt, value);

        // Act
        Result<string> result = subject;

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(value);
    }
}