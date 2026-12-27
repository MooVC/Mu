namespace Mu.Communications.PubSub.InMemorySubscriberTests;

using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Mu.Communications.Messaging;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("channel")]
    [Arguments("logger")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ChannelReader<Event> channel = missing == nameof(channel) ? default! : Channel.CreateUnbounded<Event>().Reader;
        ILogger<InMemorySubscriber> logger = missing == nameof(logger) ? default! : Substitute.For<ILogger<InMemorySubscriber>>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new InMemorySubscriber(channel, logger));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}