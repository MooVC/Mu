namespace Mu.Communications.Ipc.Grpc;

using System;
using global::Grpc.Core;
using global::Grpc.Core.Interceptors;
using Microsoft.Extensions.Logging;

/// <summary>
/// Logs unexpected gRPC server errors and hides their details from callers.
/// </summary>
/// <param name="logger">The logger that records the exception and method name.</param>
public sealed partial class ExceptionInterceptor(ILogger<ExceptionInterceptor> logger)
    : Interceptor
{
    /// <inheritdoc/>
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context)
                .ConfigureAwait(false);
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