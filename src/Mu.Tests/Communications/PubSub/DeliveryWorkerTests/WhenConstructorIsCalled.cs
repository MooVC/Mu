namespace Mu.Communications.PubSub.DeliveryWorkerTests;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Mu.Composition;
using SimpleInjector;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("composition")]
    [Arguments("logger")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        using var container = new Container();
        CompositionContext composition = missing == nameof(composition) ? default! : new(container);
        ILogger<DeliveryWorker> logger = missing == nameof(logger) ? default! : NullLogger<DeliveryWorker>.Instance;

        string expected = missing == nameof(composition)
            ? DeliveryWorker_Resources.ConstructorCompositionRequired
            : DeliveryWorker_Resources.ConstructorLoggerRequired;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new DeliveryWorker(composition, logger));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }
}