namespace Mu.Communications.PubSub.IdentityConfirmationPolicyTests;

using Mu.Communications.Messaging;
using Mu.Testing;

public sealed class WhenApplyIsCalled
{
    [Test]
    public async Task GivenNullEventThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new IdentityConfirmationPolicy<TestData.TestAggregate, TestData.TestFact, Guid>(new TestData.TestAllocator());
        Event<TestData.TestFact, Guid> @event = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Apply(@event, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo("@event");
    }

    [Test]
    public async Task GivenCanceledTokenThenReportsCancellation()
    {
        // Arrange
        var subject = new IdentityConfirmationPolicy<TestData.TestAggregate, TestData.TestFact, Guid>(new TestData.TestAllocator());
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Apply(TestData.CreateEvent(), token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    public async Task GivenEventThenConfirmsOriginIdentity()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var allocator = new TestData.TestAllocator();
        var subject = new IdentityConfirmationPolicy<TestData.TestAggregate, TestData.TestFact, Guid>(allocator);
        Event<TestData.TestFact, Guid> @event = TestData.CreateEvent();

        // Act
        await subject.Apply(@event, source.Token);

        // Assert
        _ = await Assert.That(allocator.Confirmed).IsEquivalentTo(new[] { TestData.Identity });
    }
}