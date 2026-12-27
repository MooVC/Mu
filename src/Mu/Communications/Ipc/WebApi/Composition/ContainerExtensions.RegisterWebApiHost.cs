namespace Mu.Communications.Ipc.WebApi.Composition;

using Ardalis.GuardClauses;
using Mu.Composition;
using Mu.Configuration;
using SimpleInjector;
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
            _ = Guard.Against.Null(container, message: RegisterWebApiHostContainerRequired);
            _ = Guard.Against.Null(options, message: RegisterWebApiHostOptionsRequired);
            _ = Guard.Against.OutOfRange(options.Port, nameof(options), 0, 65535, message: RegisterWebApiHostPortInvalid);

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