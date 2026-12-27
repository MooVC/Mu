namespace Mu.Composition.CompositionStartupTests;

public sealed class WhenLifecycleMethodIsCalled
{
    [Test]
    [Arguments(nameof(CompositionStartup.StartingAsync))]
    [Arguments(nameof(CompositionStartup.StartAsync))]
    [Arguments(nameof(CompositionStartup.StartedAsync))]
    [Arguments(nameof(CompositionStartup.StoppingAsync))]
    [Arguments(nameof(CompositionStartup.StopAsync))]
    [Arguments(nameof(CompositionStartup.StoppedAsync))]
    public async Task GivenCanceledTokenThenCancelsWithoutResolvingHostServices(string method)
    {
        // Arrange
        IServiceProvider services = Substitute.For<IServiceProvider>();
        var subject = new CompositionStartup(new IpcHostConfiguration { UseDefaultPort = true }, services);
        var token = new CancellationToken(canceled: true);

        Func<CancellationToken, Task> invoke = method switch
        {
            nameof(CompositionStartup.StartingAsync) => subject.StartingAsync,
            nameof(CompositionStartup.StartAsync) => subject.StartAsync,
            nameof(CompositionStartup.StartedAsync) => subject.StartedAsync,
            nameof(CompositionStartup.StoppingAsync) => subject.StoppingAsync,
            nameof(CompositionStartup.StopAsync) => subject.StopAsync,
            nameof(CompositionStartup.StoppedAsync) => subject.StoppedAsync,
            _ => throw new ArgumentOutOfRangeException(nameof(method)),
        };

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => invoke(token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(services.ReceivedCalls()).IsEmpty();
    }
}