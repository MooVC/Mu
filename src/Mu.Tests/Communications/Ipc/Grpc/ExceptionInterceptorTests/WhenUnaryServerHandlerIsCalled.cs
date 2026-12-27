namespace Mu.Communications.Ipc.Grpc.ExceptionInterceptorTests;

using global::Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Mu.Persistence;

public sealed class WhenUnaryServerHandlerIsCalled
{
    [Test]
    [Arguments("request")]
    [Arguments("context")]
    [Arguments("continuation")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        var subject = new ExceptionInterceptor(NullLogger<ExceptionInterceptor>.Instance);
        object request = missing == nameof(request) ? default! : new();
        ServerCallContext context = missing == nameof(context) ? default! : Substitute.For<ServerCallContext>();
        UnaryServerMethod<object, object> continuation = missing == nameof(continuation) ? default! : static (value, _) => Task.FromResult(value);

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.UnaryServerHandler(request, context, continuation));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenAConflictingRequestThenReturnsAlreadyExistsWithTheRequestIdentity()
    {
        // Arrange
        const string header = "mu-idempotency-conflict";
        var subject = new ExceptionInterceptor(NullLogger<ExceptionInterceptor>.Instance);
        ServerCallContext context = Substitute.For<ServerCallContext>();
        Guid identity = Guid.NewGuid();
        var conflict = new IdempotencyConflictException(identity);
        UnaryServerMethod<object, object> continuation = (_, _) => Task.FromException<object>(conflict);

        // Act
        RpcException? error = await Assert.ThrowsAsync<RpcException>(() => subject.UnaryServerHandler(new object(), context, continuation));

        // Assert
        _ = await Assert.That(error?.StatusCode).IsEqualTo(StatusCode.AlreadyExists);
        _ = await Assert.That(error?.Trailers.GetValue(header)).IsEqualTo(identity.ToString("D"));
    }

    [Test]
    public async Task GivenAnUnrelatedAlreadyExistsErrorThenForwardsTheOriginalFailure()
    {
        // Arrange
        var subject = new ExceptionInterceptor(NullLogger<ExceptionInterceptor>.Instance);
        ServerCallContext context = Substitute.For<ServerCallContext>();
        var original = new RpcException(new Status(StatusCode.AlreadyExists, "Duplicate entry."));
        UnaryServerMethod<object, object> continuation = (_, _) => Task.FromException<object>(original);

        // Act
        RpcException? error = await Assert.ThrowsAsync<RpcException>(() => subject.UnaryServerHandler(new object(), context, continuation));

        // Assert
        _ = await Assert.That(error).IsSameReferenceAs(original);
    }
}