namespace Mu.Communications.PubSub.ReflectionPolicyDirectoryTests;

using Mu.Communications.Messaging;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Testing;

public sealed class WhenFindIsCalled
{
    [Test]
    [Arguments("@event")]
    [Arguments("provider")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        var subject = new ReflectionPolicyDirectory();
        Event @event = missing == "@event" ? default! : TestData.CreateEvent();
        IServiceProvider provider = missing == nameof(provider) ? default! : Substitute.For<IServiceProvider>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = subject.Find(@event, provider));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNonGenericEventThenRejectsTheEventType()
    {
        // Arrange
        var subject = new ReflectionPolicyDirectory();
        var @event = new NonGenericEvent();
        IServiceProvider provider = Substitute.For<IServiceProvider>();

        // Act
        NotSupportedException error = Assert.Throws<NotSupportedException>(() => _ = subject.Find(@event, provider));

        // Assert
        _ = await Assert.That(error.Message).Contains(nameof(NonGenericEvent));
    }

    private sealed record NonGenericEvent
        : Event
    {
        public override DateTimeOffset CommittedAt => TestData.CommittedAt;

        public override Fact Fact => new TestData.TestFact();

        public override Ledger Ledger => TestData.CreateLedger();

        public override DateTimeOffset PreparedAt => TestData.PreparedAt;

        internal override Revision Revision => TestData.CreateRevision();
    }
}