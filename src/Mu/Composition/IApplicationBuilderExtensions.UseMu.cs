namespace Mu.Composition;

using Ardalis.GuardClauses;
using Microsoft.AspNetCore.Builder;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using static Mu.Composition.IApplicationBuilderExtensions_Resources;

/// <summary>
/// Integrates the Mu container with the ASP.NET Core request pipeline.
/// </summary>
public static partial class IApplicationBuilderExtensions
{
    extension(IApplicationBuilder host)
    {
        /// <summary>
        /// Connects the host to Simple Injector and opens a scope for each request.
        /// </summary>
        /// <param name="container">The container used to resolve Mu services.</param>
        /// <param name="options">Optional configuration for the Simple Injector middleware.</param>
        /// <param name="verify">Whether to verify the container immediately. Set to <see langword="false"/> to defer verification to host startup.</param>
        /// <returns>The configured application builder.</returns>
        /// <exception cref="ArgumentNullException">The application builder or container is null.</exception>
        /// <exception cref="InvalidOperationException">The container configuration is invalid.</exception>
        public IApplicationBuilder UseMu(Container container, Action<SimpleInjectorUseOptions>? options = default, bool verify = true)
        {
            _ = Guard.Against.Null(host, message: UseMuHostRequired);
            _ = Guard.Against.Null(container, message: UseMuContainerRequired);

            options ??= _ => { };

            if (container.ContainerScope.GetItem(typeof(CompositionContext)) is CompositionContext composition)
            {
                composition.ServiceProvider = host.ApplicationServices;
                composition.VerifyOnStartup = !verify;
            }

            host = host
                .UseSimpleInjector(container, options)
                .Use(async (context, next) =>
                {
                    using (AsyncScopedLifestyle.BeginScope(container))
                    {
                        await next(context);
                    }
                });

            if (verify)
            {
                container.Verify();
            }

            return host;
        }
    }
}