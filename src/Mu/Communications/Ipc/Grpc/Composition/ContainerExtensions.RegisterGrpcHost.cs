namespace Mu.Communications.Ipc.Grpc.Composition;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using global::Grpc.AspNetCore.Server;
using Light.GuardClauses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Mu.Composition;
using Mu.Configuration;
using SimpleInjector;
using static Light.GuardClauses.Range;
using static Mu.Communications.Ipc.Grpc.Composition.ContainerExtensions_Resources;
using OptionsFactory = Microsoft.Extensions.Options.Options;

/// <content>Configures hosted gRPC services and their listening ports.</content>
public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Applies the hosted gRPC settings to the container and its attached application services.
        /// </summary>
        /// <typeparam name="TService">The hosted gRPC service.</typeparam>
        /// <param name="options">The hosted gRPC settings.</param>
        /// <returns>The container.</returns>
        public Container RegisterGrpcHost<TService>(Hosted.GrpcOptions options)
            where TService : class
        {
            _ = container.MustNotBeNull(message: RegisterGrpcHostContainerRequired);
            _ = options.MustNotBeNull(message: RegisterGrpcHostOptionsRequired);
            _ = options.Port.MustBeIn(InclusiveBetween(IPEndPoint.MinPort, IPEndPoint.MaxPort), message: RegisterGrpcHostPortInvalid);

            var settings = new GrpcServiceOptions<TService>
            {
                EnableDetailedErrors = options.EnableDetailedErrors,
                MaxReceiveMessageSize = options.MaxReceiveMessageSize,
                MaxSendMessageSize = options.MaxSendMessageSize,
            };

            container.RegisterInstance<IOptions<GrpcServiceOptions<TService>>>(OptionsFactory.Create(settings));

            if (TryGetApplicationServices(container, out IServiceCollection? services))
            {
                if (TryGetBuiltServiceProvider(container, out IServiceProvider? serviceProvider))
                {
                    GrpcServiceOptions<TService> grpc = serviceProvider.GetRequiredService<IOptions<GrpcServiceOptions<TService>>>().Value;
                    grpc.EnableDetailedErrors = options.EnableDetailedErrors;
                    grpc.MaxReceiveMessageSize = options.MaxReceiveMessageSize;
                    grpc.MaxSendMessageSize = options.MaxSendMessageSize;
                }
                else
                {
                    _ = services.AddGrpc().AddServiceOptions<TService>(grpc =>
                    {
                        grpc.EnableDetailedErrors = options.EnableDetailedErrors;
                        grpc.MaxReceiveMessageSize = options.MaxReceiveMessageSize;
                        grpc.MaxSendMessageSize = options.MaxSendMessageSize;
                    });
                }

                var configuration = container.ContainerScope.GetItem(typeof(IpcHostConfiguration)) as IpcHostConfiguration;

                if (configuration is not null)
                {
                    _ = configuration.GrpcPorts.Add(options.Port);
                }
            }

            return container;
        }
    }

    private static bool TryGetApplicationServices(Container container, [NotNullWhen(true)] out IServiceCollection? services)
    {
        services = container.ContainerScope.GetItem(typeof(IServiceCollection)) as IServiceCollection;

        return services is not null;
    }

    private static bool TryGetBuiltServiceProvider(Container container, [NotNullWhen(true)] out IServiceProvider? serviceProvider)
    {
        serviceProvider = (container.ContainerScope.GetItem(typeof(CompositionContext)) as CompositionContext)?.ServiceProvider;

        return serviceProvider is not null;
    }
}