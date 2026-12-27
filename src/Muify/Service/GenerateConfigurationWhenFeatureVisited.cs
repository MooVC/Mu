namespace Muify.Service
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Service.GenerateConfigurationWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates the feature options record or supplies its configuration base class.
    /// </summary>
    internal sealed class GenerateConfigurationWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            Poco options = feature._Value.Metadata.Options;

            if (feature._Value.Metadata.IsOutOfScope || !CanGenerateOptions(options))
            {
                yield break;
            }

            string name = $"{feature._Value.Name}Options";

            string content = Builder
                .New<Definition>()
                .For<Record>(record => record
                    .DerivesFrom((Name: "Options", Qualifier: "Mu.Configuration"))
                    .Named(name)
                    .ForkOn(
                        _ => !options.IsUndefined,
                        @true: declaration => declaration
                            .WithExtensibility(Modifiers.Implicit)
                            .WithScope(Scopes.Unspecified),
                        @false: declaration => declaration))
                .From(feature.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.{name}");
        }

        private static bool CanGenerateOptions(Poco options)
        {
            return options.IsUndefined
                || (options.IsPartial
                    && !options.HasBase
                    && options.Characteristics.IsClass
                    && options.Characteristics.IsRecord);
        }
    }
}