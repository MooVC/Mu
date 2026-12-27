namespace Mu.Composition;

using System;
using Ardalis.GuardClauses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using SimpleInjector;
using SimpleInjector.Integration.ServiceCollection;
using static Mu.Composition.WebApplicationBuilderExtensions_Resources;

/// <summary>
/// Configures and builds ASP.NET Core applications that host Mu features.
/// </summary>
public static partial class WebApplicationBuilderExtensions
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        /// Builds the web application and connects its request pipeline to Mu.
        /// </summary>
        /// <param name="add">Optional customization of Simple Injector service registration.</param>
        /// <param name="kestrel">Optional configuration for Kestrel listeners.</param>
        /// <param name="use">Optional customization of the Simple Injector middleware.</param>
        /// <returns>The configured application, ready for endpoint registration and startup.</returns>
        public WebApplication BuildMu(
            Action<SimpleInjectorAddOptions>? add = default,
            Action<KestrelServerOptions>? kestrel = default,
            Action<SimpleInjectorUseOptions>? use = default)
        {
            return builder.BuildMu(out _, add, kestrel, use);
        }

        /// <summary>
        /// Builds the web application and exposes the Mu container for further registrations.
        /// </summary>
        /// <param name="container">The existing Mu container, or a new container if Mu has not yet been added.</param>
        /// <param name="add">Optional customization of Simple Injector service registration.</param>
        /// <param name="kestrel">Optional configuration for Kestrel listeners.</param>
        /// <param name="use">Optional customization of the Simple Injector middleware.</param>
        /// <returns>The configured application, ready for endpoint registration and startup.</returns>
        public WebApplication BuildMu(
            out Container container,
            Action<SimpleInjectorAddOptions>? add = default,
            Action<KestrelServerOptions>? kestrel = default,
            Action<SimpleInjectorUseOptions>? use = default)
        {
            _ = Guard.Against.Null(builder, message: BuildMuBuilderRequired);

            var composition = CompositionContext.Find(builder.Services);

            if (composition is null)
            {
                _ = builder.Services.AddMu(out container, options: add);
            }
            else
            {
                container = composition.Container;

                if (add is not null && composition.IntegrationOptions is not null)
                {
                    add.Invoke(composition.IntegrationOptions);
                }
            }

            WebApplication host = builder
                .ConfigureMu(kestrel: kestrel)
                .Build();

            _ = host.UseMu(container, options: use, verify: false);

            return host;
        }
    }
}