namespace Mu.ResultExtensionsTests;

using Mu.Testing;

public sealed class WhenThenIsCalled
{
    [Test]
    public async Task GivenNullTaskThenIdentifiesTheArgument()
    {
        // Arrange
        Task<Result<string>> result = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => result.Then(_ => Task.CompletedTask));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(result));
    }

    [Test]
    public async Task GivenMissingCallbackThenRejectsItBeforeAwaitingTheResult()
    {
        // Arrange
        Task<Result<string>> result = Task.FromCanceled<Result<string>>(new CancellationToken(canceled: true));
        Func<string, Task> success = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => result.Then(success));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(success));
    }

    [Test]
    public async Task GivenSuccessfulResultTaskThenInvokesSuccessAction()
    {
        // Arrange
        Task<Result<string>> subject = Task.FromResult<Result<string>>(TestData.ResultValue);
        string? observed = default;

        // Act
        Result<string> result = await subject.Then(value =>
        {
            observed = value;

            return Task.CompletedTask;
        });

        // Assert
        _ = await Assert.That(result.Value).IsEqualTo(TestData.ResultValue);
        _ = await Assert.That(observed).IsEqualTo(TestData.ResultValue);
    }

    [Test]
    public async Task GivenUnsuccessfulResultTaskThenDoesNotInvokeSuccessAction()
    {
        // Arrange
        Task<Result<string>> subject = Task.FromResult<Result<string>>(TestData.CreateFailure());
        bool invoked = false;

        // Act
        Result<string> result = await subject.Then(_ =>
        {
            invoked = true;

            return Task.CompletedTask;
        });

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsFalse();
        _ = await Assert.That(invoked).IsFalse();
    }
}