namespace Mu.Communications.Ipc.WebApi.Composition;

using System.Net;
using Light.GuardClauses;
using Mu.Composition;
using Mu.Configuration;
using SimpleInjector;
using static Light.GuardClauses.Range;
using static Mu.Communications.Ipc.WebApi.Composition.ContainerExtensions_Resources;
using OptionsFactory = Microsoft.Extensions.Options.Options;

/// <content>Configures hosted Web API request limits and listening ports.</content>
public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Applies hosted Web API settings to the container and its attached application.
        /// </summary>
        /// <typeparam name="TService">The hosted service.</typeparam>
        /// <param name="options">The hosted Web API settings.</param>
        /// <returns>The container.</returns>
        public Container RegisterWebApiHost<TService>(Hosted.WebApiOptions options)
            where TService : class
        {
            _ = container.MustNotBeNull(message: RegisterWebApiHostContainerRequired);
            _ = options.MustNotBeNull(message: RegisterWebApiHostOptionsRequired);
            _ = options.Port.MustBeIn(InclusiveBetween(IPEndPoint.MinPort, IPEndPoint.MaxPort), message: RegisterWebApiHostPortInvalid);

            if (options.MaxRequestBodySize < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), RegisterWebApiHostBodySizeInvalid);
            }

            var settings = new WebApiServiceOptions<TService> { MaxRequestBodySize = options.MaxRequestBodySize };
            container.RegisterInstance(OptionsFactory.Create(settings));

            if (container.ContainerScope.GetItem(typeof(IpcHostConfiguration)) is IpcHostConfiguration configuration)
            {
                _ = configuration.WebApiPorts.Add(options.Port);
            }

            return container;
        }
    }
}