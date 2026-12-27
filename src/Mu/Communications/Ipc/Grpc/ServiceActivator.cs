namespace Mu.Communications.Ipc.Grpc;

using System;
using global::Grpc.AspNetCore.Server;
using Light.GuardClauses;
using SimpleInjector;
using static Mu.Communications.Ipc.Grpc.ServiceActivator_Resources;

/// <summary>
/// Resolves gRPC services from Simple Injector and leaves their disposal to the container.
/// </summary>
/// <typeparam name="TService">The gRPC service to activate.</typeparam>
/// <param name="container">The container that manages the service lifetime.</param>
public sealed class ServiceActivator<TService>(Container container)
    : IGrpcServiceActivator<TService>
    where TService : class
{
    private readonly Container _container = container.MustNotBeNull(message: ConstructorContainerRequired);

    /// <inheritdoc/>
    public GrpcActivatorHandle<TService> Create(IServiceProvider serviceProvider)
    {
        _ = serviceProvider.MustNotBeNull(message: CreateServiceProviderRequired);

        TService instance = _container.GetInstance<TService>();

        return new GrpcActivatorHandle<TService>(instance, created: false, state: default);
    }

    /// <inheritdoc/>
    public ValueTask ReleaseAsync(GrpcActivatorHandle<TService> service)
    {
        _ = service.MustNotBeDefault(message: ReleaseAsyncServiceRequired);

        return ValueTask.CompletedTask;
    }
}