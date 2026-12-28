namespace Mu.Communications.PubSub.ReflectionPolicyDirectoryTests;

using Mu.Communications.Messaging;
using Mu.Testing;

public sealed partial class WhenFindIsCalled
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
}