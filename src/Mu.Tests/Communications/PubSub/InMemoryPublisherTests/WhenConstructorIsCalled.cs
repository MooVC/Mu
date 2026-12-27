namespace Mu.Communications.PubSub.InMemoryPublisherTests;

using System.Threading.Channels;
using Mu.Communications.Messaging;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullChannelThenIdentifiesTheArgument()
    {
        // Arrange
        ChannelWriter<Event> channel = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new InMemoryPublisher(channel));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(channel));
    }
}