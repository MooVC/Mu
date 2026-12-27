namespace Mu.Communications.Ipc.Grpc;

using System;
using global::Grpc.AspNetCore.Server;
using SimpleInjector;

/// <summary>
/// Resolves gRPC services from Simple Injector and leaves their disposal to the container.
/// </summary>
/// <typeparam name="TService">The gRPC service to activate.</typeparam>
/// <param name="container">The container that manages the service lifetime.</param>
public sealed class ServiceActivator<TService>(Container container)
    : IGrpcServiceActivator<TService>
    where TService : class
{
    /// <inheritdoc/>
    public GrpcActivatorHandle<TService> Create(IServiceProvider serviceProvider)
    {
        TService instance = container.GetInstance<TService>();

        return new GrpcActivatorHandle<TService>(instance, created: false, state: default);
    }

    /// <inheritdoc/>
    public ValueTask ReleaseAsync(GrpcActivatorHandle<TService> service)
    {
        return ValueTask.CompletedTask;
    }
}