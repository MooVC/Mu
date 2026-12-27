namespace Muify.Service
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Service.GenerateBaseWhenFeatureVisited_Resources;

    /// <summary>
    /// Adds the creation, transition or query base type to an eligible partial request record.
    /// </summary>
    internal sealed class GenerateBaseWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (!feature._Value.Metadata.IsPartial || feature._Value.Metadata.HasBase || feature._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            string name = feature._Value.Type.IsMutational
                ? feature._Value.Mutational.Type.ToString()
                : "Query";

            Symbol aggregate = (feature.Features.Unit._Value.Name, feature.Features.Unit.Namespace);

            Token[] arguments = feature._Value.Type.IsMutational && feature._Value.Mutational.Type.IsTransitional
                ? new Token[] { aggregate, feature.Features.Unit._Value.Identity.GetSymbol(feature.Features.Unit.Namespace) }
                : new Token[] { aggregate };

            var content = Builder
                .New<Definition>()
                .For<Record>(record => record
                    .DerivesFrom(@base => @base
                        .Named((Name: name, Qualifier: "Mu.Modelling.Behavior"))
                        .WithGenerics(arguments))
                    .Named(feature._Value.Name))
                .From(feature.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.{feature._Value.Name}");
        }
    }
}