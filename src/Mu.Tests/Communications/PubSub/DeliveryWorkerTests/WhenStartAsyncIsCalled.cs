namespace Mu.Communications.PubSub.DeliveryWorkerTests;

using Microsoft.Extensions.Logging.Abstractions;
using MooVC;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub.Composition;
using Mu.Communications.PubSub.Configuration;
using Mu.Composition;
using Mu.Persistence;
using Mu.Testing;
using SimpleInjector;

public sealed class WhenStartAsyncIsCalled
{
    [Test]
    public async Task GivenCancelledTokenThenReportsCancellation()
    {
        // Arrange
        using var container = new Container();
        using var worker = new DeliveryWorker(new CompositionContext(container), NullLogger<DeliveryWorker>.Instance);
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => worker.StartAsync(token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    public async Task GivenMissingPolicyDependencyThenFailsBeforeConsumingEvents()
    {
        // Arrange
        using var container = new Container();
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, IdentityConfirmationPolicy<TestData.TestAggregate, TestData.TestFact, Guid>>();
        using var worker = new DeliveryWorker(new CompositionContext(container), NullLogger<DeliveryWorker>.Instance);

        // Act
        ActivationException? error = await Assert.ThrowsAsync<ActivationException>(() => worker.StartAsync(CancellationToken.None));

        // Assert
        _ = await Assert.That(error!.Message).Contains("IAllocator");
    }

    [Test]
    public async Task GivenUnsupportedStoreThenFailsBeforeConsumingEvents()
    {
        // Arrange
        using var container = new Container();
        IWriteStore<TestData.TestAggregate, Guid> store = Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();
        _ = store.Delivery.Returns((IDeliveryStore?)null);
        container.RegisterInstance(store);
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>();
        using var worker = new DeliveryWorker(new CompositionContext(container), NullLogger<DeliveryWorker>.Instance);

        // Act
        InvalidOperationException? error = await Assert.ThrowsAsync<InvalidOperationException>(() => worker.StartAsync(CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.Message).IsEqualTo(Dispatcher_Resources.DeliverStoreRequired.Format(typeof(TestData.TestAggregate)));
    }

    [Test]
    public async Task GivenABlockedSubscriberAndTransientStorageFailureThenThePolicyRecoversIndependently()
    {
        // Arrange
        using var container = new Container();
        var blocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recovered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int attempts = 0;
        int stopped = 0;
        IDeliveryStore delivery = Substitute.For<IDeliveryStore>();
        IWriteStore<TestData.TestAggregate, Guid> store = Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();
        _ = store.Delivery.Returns(delivery);

        _ = delivery.Deliver(Arg.Any<Subscription>(), Arg.Any<Func<Event, CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => Poll(call.Arg<Subscription>(), call.Arg<CancellationToken>()));

        container.RegisterInstance(store);
        container.RegisterInstance(Substitute.For<IPolicy>());
        container.RegisterInstance(new DeliveryOptions { PollInterval = TimeSpan.FromMilliseconds(1) });
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, IPolicy>();
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>();
        using var worker = new DeliveryWorker(new CompositionContext(container), NullLogger<DeliveryWorker>.Instance);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        // Act
        await worker.StartAsync(timeout.Token);
        await recovered.Task.WaitAsync(timeout.Token);
        await worker.StopAsync(timeout.Token);

        // Assert
        _ = await Assert.That(attempts).IsEqualTo(2);
        _ = await Assert.That(stopped).IsEqualTo(2);

        async Task<DeliveryStatus> Poll(Subscription subscription, CancellationToken token)
        {
            if (subscription.Name == typeof(IPolicy).FullName)
            {
                blocked.SetResult();
            }
            else
            {
                await blocked.Task.WaitAsync(token);

                if (++attempts == 1)
                {
                    throw new IOException();
                }

                recovered.SetResult();
            }

            try
            {
                await Task.Delay(Timeout.Infinite, token);
            }
            finally
            {
                _ = Interlocked.Increment(ref stopped);
            }

            return DeliveryStatus.Idle;
        }
    }
}