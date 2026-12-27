namespace Mu.Composition;

using System;
using Ardalis.GuardClauses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using static Mu.Composition.WebApplicationBuilderExtensions_Resources;

public static partial class WebApplicationBuilderExtensions
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        /// Registers the startup service that configures listeners for hosted features.
        /// </summary>
        /// <param name="kestrel">Optional Kestrel settings. When omitted, Mu supplies a default listener if no features specify ports.</param>
        /// <returns>The configured builder.</returns>
        public WebApplicationBuilder ConfigureMu(Action<KestrelServerOptions>? kestrel = default)
        {
            _ = Guard.Against.Null(builder, message: ConfigureMuBuilderRequired);

            CompositionStartup.Configure(builder.Services).UseDefaultPort = kestrel is null;

            if (kestrel is not null)
            {
                _ = builder.WebHost.ConfigureKestrel(kestrel);
            }

            return builder;
        }
    }
}