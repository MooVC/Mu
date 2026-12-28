namespace Mu.Communications.PubSub.Configuration.DeliveryOptionsTests;

public sealed class WhenPollIntervalIsSet
{
    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    [Arguments(2147483648L)]
    public async Task GivenUnsupportedIntervalThenIdentifiesTheArgument(long milliseconds)
    {
        // Arrange
        var value = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new DeliveryOptions { PollInterval = value });

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(value));
        _ = await Assert.That(error.Message).StartsWith(DeliveryOptions_Resources.PollIntervalInvalid);
    }
}