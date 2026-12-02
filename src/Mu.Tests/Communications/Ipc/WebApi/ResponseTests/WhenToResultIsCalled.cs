namespace Mu.Communications.Ipc.WebApi.ResponseTests;

public sealed class WhenToResultIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenNoValueOrFailuresThenThrowsInvalidOperationException(bool successful)
    {
        // Arrange
        var response = new Response<string> { IsSuccessful = successful };

        // Act
        Exception? exception = Capture(() => _ = response.ToResult());

        // Assert
        _ = await Assert.That(exception).IsTypeOf<InvalidOperationException>();
    }

    private static Exception? Capture(Action action)
    {
        try
        {
            action();

            return default;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}