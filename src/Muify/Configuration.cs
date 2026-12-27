namespace Muify
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Muify.Configuration_Resources;
    using Options = MooVC.Syntax.CSharp.Options;

    /// <summary>
    /// Defines the C# rendering conventions shared by Muify generators.
    /// </summary>
    internal static class Configuration
    {
        /// <summary>
        /// Gets the rendering options for file-scoped namespaces and globally qualified type names.
        /// </summary>
        /// <value>The shared C# options used when rendering generated files and symbol references.</value>
        public static Options Options { get; } = new Options()
            .WithNamespace(Qualifier.Options.File)
            .WithTypes(types => types
                .WithQualifications(qualifications => qualifications
                    .WithFormat(Qualification.Options.Formats.Global)));

        /// <summary>
        /// Renders a symbol using the configured type naming conventions.
        /// </summary>
        /// <param name="symbol">The type or member to reference in generated code.</param>
        /// <returns>The rendered C# reference.</returns>
        public static string Render(Symbol symbol)
        {
            _ = symbol.MustNotBeNull(message: RenderSymbolRequired);

            return symbol.ToSnippet(Options.Types);
        }

        /// <summary>
        /// Provides Simple Injector lifestyle symbols for generated registrations.
        /// </summary>
        public static partial class LifeStyles
        {
            /// <summary>
            /// The lifestyle that shares an instance within a scope.
            /// </summary>
            public static readonly Symbol Scoped = (Name: "Lifestyle.Scoped", Qualifier: "SimpleInjector");

            /// <summary>
            /// The lifestyle that shares one instance across the container.
            /// </summary>
            public static readonly Symbol Singleton = (Name: "Lifestyle.Singleton", Qualifier: "SimpleInjector");

            /// <summary>
            /// The lifestyle that creates a new instance on each resolution.
            /// </summary>
            public static readonly Symbol Transient = (Name: "Lifestyle.Transient", Qualifier: "SimpleInjector");
        }
    }
}