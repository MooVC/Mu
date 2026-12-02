namespace Mu.Configuration.OptionsTests;

using System.Text.Json;

public sealed class WhenDeserializeIsCalled
{
    [Test]
    public async Task GivenEmptySettingsThenHostedAndRemoteWebApiDefaultsAreAvailable()
    {
        // Arrange
        const string settings = "{}";
        const string expectedAddress = "http://localhost:5000";
        const long expectedRequestLimit = 30_000_000;
        const int expectedPort = 5000;
        const int expectedTimeoutSeconds = 30;

        // Act
        Options result = JsonSerializer.Deserialize<Options>(settings)!;

        // Assert
        _ = await Assert.That(result.Hosted.WebApi.Port).IsEqualTo(expectedPort);
        _ = await Assert.That(result.Hosted.WebApi.MaxRequestBodySize).IsEqualTo(expectedRequestLimit);
        _ = await Assert.That(result.Remote.WebApi.Address).IsEqualTo(new Uri(expectedAddress));
        _ = await Assert.That(result.Remote.WebApi.MaxResponseContentBufferSize).IsEqualTo((long)int.MaxValue);
        _ = await Assert.That(result.Remote.WebApi.Timeout).IsEqualTo(TimeSpan.FromSeconds(expectedTimeoutSeconds));
    }

    [Test]
    public async Task GivenWebApiSettingsWhenRoundTrippedThenDisabledBodyLimitAndClientSettingsArePreserved()
    {
        // Arrange
        const int port = 7000;
        const long bufferSize = 1024;
        const int timeoutSeconds = 45;

        var options = new Options
        {
            Hosted = new Hosted
            {
                Ipc = IpcType.WebApi,
                WebApi = new() { MaxRequestBodySize = null, Port = port },
            },
            Remote = new Remote
            {
                Ipc = IpcType.WebApi,
                WebApi = new()
                {
                    Address = new Uri("https://example.test"),
                    MaxResponseContentBufferSize = bufferSize,
                    Timeout = TimeSpan.FromSeconds(timeoutSeconds),
                },
            },
        };

        string serialized = JsonSerializer.Serialize(options);

        // Act
        Options result = JsonSerializer.Deserialize<Options>(serialized)!;

        // Assert
        _ = await Assert.That(result).IsEqualTo(options);
        _ = await Assert.That(result.Hosted.WebApi.MaxRequestBodySize).IsNull();
        _ = await Assert.That(result.Hosted.WebApi.Port).IsEqualTo(port);
        _ = await Assert.That(result.Remote.WebApi.MaxResponseContentBufferSize).IsEqualTo(bufferSize);
        _ = await Assert.That(result.Remote.WebApi.Timeout).IsEqualTo(options.Remote.WebApi.Timeout);
    }
}