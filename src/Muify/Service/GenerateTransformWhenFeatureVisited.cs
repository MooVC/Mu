namespace Muify.Service
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Service.GenerateTransformWhenFeatureVisited_Resources;
    using Attribute = Mu.Modelling.Attribute;
    using Parameter = Mu.Modelling.Parameter;
    using Result = MooVC.Syntax.CSharp.Result;

    /// <summary>
    /// Generates a transformation that copies matching fact members to the aggregate.
    /// </summary>
    internal sealed class GenerateTransformWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (!CanGenerateTransform(feature._Value))
            {
                yield break;
            }

            Symbol aggregate = (feature.Features.Unit._Value.Name, feature.Features.Unit.Namespace);
            Symbol fact = (feature._Value.Mutational.Fact, feature.Namespace);

            string[] assignments = feature.Features.Unit._Value.Attributes
                .Where(attribute => feature._Value.Parameters.Any(parameter => IsMatch(attribute, parameter)))
                .Select(attribute => $"{attribute.Name} = fact.{attribute.Name},")
                .ToArray();

            Snippet body = Snippet
                .From(Configuration.Options, assignments)
                .Block(Configuration.Options, "return aggregate with")
                .Append(';')
                .Prepend(
                    Configuration.Options,
                    GuardClause.NotNull("aggregate", ObserveAggregateRequired),
                    GuardClause.NotNull("fact", ObserveFactRequired),
                    Snippet.Blank);

            string content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .DerivesFrom(@base => @base
                        .Named((Name: "ITransform", Qualifier: "Mu.Modelling.Services"))
                        .WithGenerics(aggregate, fact))
                    .IsPartial(false)
                    .Named("Transform")
                    .WithMethods(apply => apply
                        .Accepts((Name: "Aggregate", Type: aggregate))
                        .Accepts((Name: "Fact", Type: fact))
                        .Named("Apply")
                        .Returns(result => result
                            .OfType(aggregate)
                            .WithMode(Result.Modes.Synchronous))
                        .WithBody(body))
                    .WithScope(Scopes.Internal))
                .From(feature.Namespace)
                .Referencing(feature.Features.Unit.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.Transform");
        }

        private static bool CanGenerateTransform(Feature feature)
        {
            return !feature.Type.IsNonMutational
                && feature.Metadata.Transforms.IsDefaultOrEmpty
                && !feature.Metadata.IsOutOfScope;
        }

        private static bool IsMatch(Attribute attribute, Parameter parameter)
        {
            return parameter.Name.Equals(attribute.Name.ToString())
                && parameter.Type == attribute.Type;
        }
    }
}