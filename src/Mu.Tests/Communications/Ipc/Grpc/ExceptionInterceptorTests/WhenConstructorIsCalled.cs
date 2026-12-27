namespace Mu.Communications.Ipc.Grpc.ExceptionInterceptorTests;

using Microsoft.Extensions.Logging;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullLoggerThenIdentifiesTheArgument()
    {
        // Arrange
        ILogger<ExceptionInterceptor> logger = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new ExceptionInterceptor(logger));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(logger));
    }
}