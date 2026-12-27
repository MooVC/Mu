namespace Mu.Communications.Ipc.Grpc.ServiceActivatorTests;

using global::Grpc.AspNetCore.Server;
using Light.GuardClauses.Exceptions;
using SimpleInjector;

public sealed class WhenReleaseAsyncIsCalled
{
    [Test]
    public async Task GivenDefaultHandleThenIdentifiesTheArgument()
    {
        // Arrange
        using var container = new Container();
        var subject = new ServiceActivator<object>(container);
        GrpcActivatorHandle<object> service = default;

        // Act
        ArgumentDefaultException? error = await Assert.ThrowsAsync<ArgumentDefaultException>(() => subject.ReleaseAsync(service).AsTask());

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(service));
    }
}