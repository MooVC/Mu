namespace Muify.Hosting
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using Mu.Modelling;
    using static Muify.Hosting.GenerateProgramWhenApplicationVisited_Resources;

    /// <summary>
    /// Generates <c>Main</c> for an executable with a build method and no existing entry point.
    /// </summary>
    internal sealed class GenerateProgramWhenApplicationVisited
        : IModelVisitor<Model.Graph.Metadata, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Metadata metadata)
        {
            _ = metadata.MustNotBeNull(message: ObserveMetadataRequired);

            if (!CanGenerateProgram(metadata._Value))
            {
                yield break;
            }

            string @namespace = metadata._Value.ApplicationNamespace;
            string method = metadata._Value.BuildName;

            Snippet body = Snippet.From(
                Configuration.Options,
                GuardClause.NotNull("args", ObserveArgumentsRequired),
                Snippet.Blank,
                "var builder = global::Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);",
                $"await using var app = global::{@namespace}.WebApplicationBuilderExtensions.{method}(builder);",
                "await app.RunAsync().ConfigureAwait(false);")
                .Block(Configuration.Options, "public static async global::System.Threading.Tasks.Task Main(string[] args)");

            Snippet content = body
                .Block(Configuration.Options, "internal static class Program")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, $"namespace {@namespace};")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, "#nullable enable");

            yield return new File(content, $"{@namespace}.Program");
        }

        private static bool CanGenerateProgram(Model.Semantics metadata)
        {
            return metadata.IsExecutable
                && !metadata.HasProgram
                && !string.IsNullOrEmpty(metadata.BuildName);
        }
    }
}