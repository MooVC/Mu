namespace Mu.Communications.PubSub.InMemoryPolicyApplicatorTests;

using Microsoft.Extensions.DependencyInjection;

public sealed class WhenStartAsyncIsCalled
{
    [Test]
    public async Task GivenNullSubscriberThenIdentifiesTheArgument()
    {
        // Arrange
        ISubscriber subscriber = default!;
        var subject = new InMemoryPolicyApplicator(Substitute.For<IPolicyDirectory>(), Substitute.For<IServiceScopeFactory>(), [subscriber]);

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.StartAsync(CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(subscriber));
    }

    [Test]
    public async Task GivenCanceledTokenThenReportsCancellation()
    {
        // Arrange
        var subject = new InMemoryPolicyApplicator(Substitute.For<IPolicyDirectory>(), Substitute.For<IServiceScopeFactory>(), []);
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.StartAsync(token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }
}