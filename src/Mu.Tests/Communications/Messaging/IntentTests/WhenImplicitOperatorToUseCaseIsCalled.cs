namespace Mu.Communications.Messaging.IntentTests;

using Mu.Testing;

public sealed class WhenImplicitOperatorToUseCaseIsCalled
{
    [Test]
    public async Task GivenIntentThenReturnsUseCase()
    {
        // Arrange
        var useCase = new TestData.TestMutation();
        var subject = new Intent<TestData.TestMutation>(TestData.CreateLedger(), TestData.PreparedAt, useCase);

        // Act
        TestData.TestMutation result = subject;

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(useCase);
    }

    [Test]
    public async Task GivenNullRequestThenIdentifiesTheArgument()
    {
        // Arrange
        Intent<TestData.TestMutation> request = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (TestData.TestMutation)request);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(request));
    }
}