namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateIdentifierImplicitConversionWhenComponentVisited_Resources;
    using Conversion = MooVC.Syntax.CSharp.Conversion;

    /// <summary>
    /// Generates an implicit conversion from an entity to its identifier.
    /// </summary>
    internal sealed class GenerateIdentifierImplicitConversionWhenComponentVisited
        : IModelVisitor<Model.Graph.Areas.Area.Components.Component, File>,
          IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Components.Component, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Components.Component component)
        {
            _ = component.MustNotBeNull(message: ObserveComponentRequired);

            return Generate(component._Value, component.Namespace);
        }

        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Components.Component component)
        {
            _ = component.MustNotBeNull(message: ObserveComponentRequired);

            return Generate(component._Value, component.Namespace);
        }

        private static IEnumerable<File> Generate(Component component, Qualifier @namespace)
        {
            if (component.Metadata.Identifier.HasImplicitConversion || component.Identifier.IsUndefined)
            {
                yield break;
            }

            string body = Body.Format(component.Identifier.Name, SymbolDisplay.FormatLiteral(ImplicitSubjectRequired, quote: true));

            var content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Named(component.Name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithOperators(operators => operators
                        .WithConversions(conversion => conversion
                            .ForType(component.Identifier.Type)
                            .WithBody(Snippet.From(body))
                            .WithDirection(Conversion.Intents.To)
                            .WithMode(Conversion.Types.Implicit)))
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ImportReferences(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Identifier.Conversion.Implicit");
        }
    }
}