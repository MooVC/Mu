namespace Mu.ResultExtensionsTests;

using Mu.Testing;

public sealed class WhenSelectIsCalled
{
    private const int ProjectedValue = 6;

    [Test]
    [Arguments("result")]
    [Arguments("success")]
    public async Task GivenMissingInputWithSynchronousSelectorThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        // A canceled task exposes any attempt to await the result before checking the selector.
        Task<Result<string>> result = missing == nameof(result) ? default! : Task.FromCanceled<Result<string>>(new CancellationToken(canceled: true));
        Func<string, int> success = missing == nameof(success) ? default! : value => value.Length;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => result.Select(success));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("result")]
    [Arguments("success")]
    public async Task GivenMissingInputWithAsyncSelectorThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        // A canceled task exposes any attempt to await the result before checking the selector.
        Task<Result<string>> result = missing == nameof(result) ? default! : Task.FromCanceled<Result<string>>(new CancellationToken(canceled: true));
        Func<string, Task<int>> success = missing == nameof(success) ? default! : value => Task.FromResult(value.Length);

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => result.Select(success));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenSuccessfulResultTaskThenProjectsValue()
    {
        // Arrange
        Task<Result<string>> subject = Task.FromResult<Result<string>>(TestData.ResultValue);

        // Act
        Result<int> result = await subject.Select(value => value.Length);

        // Assert
        _ = await Assert.That(result.Value).IsEqualTo(ProjectedValue);
    }

    [Test]
    public async Task GivenSuccessfulResultTaskWhenAsyncThenProjectsValue()
    {
        // Arrange
        Task<Result<string>> subject = Task.FromResult<Result<string>>(TestData.ResultValue);

        // Act
        Result<int> result = await subject.Select(value => Task.FromResult(value.Length));

        // Assert
        _ = await Assert.That(result.Value).IsEqualTo(ProjectedValue);
    }
}