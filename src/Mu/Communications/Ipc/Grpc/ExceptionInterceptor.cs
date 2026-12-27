namespace Mu.Communications.Ipc.Grpc;

using System;
using global::Grpc.Core;
using global::Grpc.Core.Interceptors;
using Light.GuardClauses;
using Microsoft.Extensions.Logging;
using Mu.Persistence;
using static Mu.Communications.Ipc.Grpc.ExceptionInterceptor_Resources;

/// <summary>
/// Logs unexpected gRPC server errors and hides their details from callers.
/// </summary>
/// <param name="logger">The logger that records the exception and method name.</param>
public sealed partial class ExceptionInterceptor(ILogger<ExceptionInterceptor> logger)
    : Interceptor
{
    private readonly ILogger<ExceptionInterceptor> _logger = logger.MustNotBeNull(message: ConstructorLoggerRequired);

    /// <inheritdoc/>
    /// <exception cref="RpcException">A reused identity with different content produces AlreadyExists and a conflict trailer.</exception>
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        _ = request.MustNotBeNull(message: UnaryServerHandlerRequestRequired);
        _ = context.MustNotBeNull(message: UnaryServerHandlerContextRequired);
        _ = continuation.MustNotBeNull(message: UnaryServerHandlerContinuationRequired);

        try
        {
            return await continuation(request, context)
                .ConfigureAwait(false);
        }
        catch (IdempotencyConflictException conflict)
        {
            var trailers = new Metadata { { IdempotencyHeaders.Conflict, conflict.Identity.ToString("D") } };

            throw new RpcException(new Status(StatusCode.AlreadyExists, conflict.Message), trailers);
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogUnhandledGrpcError(ex, context.Method);

            throw new RpcException(new Status(StatusCode.Internal, "An internal server error occurred."));
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "Unhandled Exception Executing gRPC method {Method}")]
    private partial void LogUnhandledGrpcError(Exception exception, string method);
}