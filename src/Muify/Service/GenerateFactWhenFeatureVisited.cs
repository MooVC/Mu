namespace Muify.Service
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Service.GenerateFactWhenFeatureVisited_Resources;
    using Conversion = MooVC.Syntax.CSharp.Conversion;
    using Parameter = MooVC.Syntax.CSharp.Parameter;

    /// <summary>
    /// Generates a fact record from the payload of a mutating feature request.
    /// </summary>
    internal sealed class GenerateFactWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (feature._Value.Metadata.HasFact || feature._Value.Mutational.Fact.IsUnnamed)
            {
                yield break;
            }

            Name fact = feature._Value.Mutational.Fact;
            Symbol request = (feature._Value.Name, Qualifier: feature.Namespace);
            Symbol unit = (feature.Features.Unit._Value.Name, Qualifier: feature.Features.Unit.Namespace);
            Symbol definition = (fact, Qualifier: feature.Namespace);

            Parameter[] payload = feature._Value.Parameters
                .OrderBy(parameter => parameter.Name)
                .Select(parameter => Parameter.Undefined.Named(parameter.Name).OfType(parameter.Type))
                .ToArray();

            Parameter[] parameters = payload
                .Append((Name: "Identity", Type: typeof(Guid)))
                .Append((Name: "Proposed", Type: typeof(DateTimeOffset)))
                .OrderBy(parameter => parameter.Name)
                .ToArray();

            var body = payload
                .Select(parameter => $"{parameter.Name.ToSnippet(Identifier.Options.Pascal)} = {parameter.Name.ToSnippet(Variable.Options.Camel)};")
                .ToSnippet(Configuration.Options);

            Constructor constructor = Constructor.Undefined
                .WithBody(body)
                .WithScope(Scopes.Internal);

            Property[] properties = payload
                .Select(parameter => Property.Undefined
                    .Named(parameter.Name.ToSnippet(Identifier.Options.Pascal).ToString())
                    .OfType(parameter.Type))
                .ToArray();

            string arguments = string.Join(", ", payload.Select(parameter => $"subject.{parameter.Name.ToSnippet(Identifier.Options.Pascal)}"));

            Snippet content = Builder
                .New<Definition>()
                .For<Record>(record => record
                    .DerivesFrom(@base => @base
                        .Named((Name: "Fact", Qualifier: "Mu.Modelling.Behavior"))
                        .WithGenerics(unit))
                    .Implements(@interface => @interface
                        .Named((Name: "IConvertFrom", Qualifier: "Mu.Modelling.Behavior"))
                        .WithArguments(definition, request))
                    .Named(fact)
                    .WithConstructors(
                        constructor.WithParameters(payload),
                        constructor
                            .AttributedWith(attribute => attribute
                                .Named((Name: "JsonConstructorAttribute", Qualifier: "System.Text.Json.Serialization")))
                            .WithArguments("identity", "proposed")
                            .WithParameters(parameters))
                    .WithOperators(operators => operators
                        .WithConversions(conversion => conversion
                            .ForType(request)
                            .WithBody(Snippet.From(
                                Configuration.Options,
                                GuardClause.NotNull("subject", ObserveSubjectRequired),
                                Snippet.Blank,
                                $"return new {fact}({arguments});"))
                            .WithDirection(Conversion.Intents.From)
                            .WithMode(Conversion.Types.Implicit)))
                    .WithProperties(properties))
                .From(feature.Namespace)
                .ImportReferences(feature.Namespace)
                .ToSnippet(Configuration.Options)
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, "#nullable enable annotations");

            yield return new File(content, $"{feature.Namespace}.{fact}");
        }
    }
}