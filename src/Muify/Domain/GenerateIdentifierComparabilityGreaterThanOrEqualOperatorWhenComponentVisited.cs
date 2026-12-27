namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateIdentifierComparabilityGreaterThanOrEqualOperatorWhenComponentVisited_Resources;

    /// <summary>
    /// Generates <c>&gt;=</c> to compare an entity with an identifier using <c>CompareTo</c>.
    /// </summary>
    internal sealed class GenerateIdentifierComparabilityGreaterThanOrEqualOperatorWhenComponentVisited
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

        private static bool CanGenerate(Component component)
        {
            return component.Metadata.Identifier.Comparability.IsComparable != Presence.NotApplicable
                && !component.Metadata.Identifier.Comparability.HasGreaterThanOrEqualOperator
                && !component.Identifier.IsUndefined;
        }

        private static IEnumerable<File> Generate(Component component, Qualifier @namespace)
        {
            if (!CanGenerate(component))
            {
                yield break;
            }

            var content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Named(component.Name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithOperators(operators => operators
                        .WithComparisons(greaterThanOrEqual => greaterThanOrEqual
                            .To(component.Identifier.Type)
                            .WithBody("return left is not null && left.CompareTo(right) >= 0;")
                            .WithOperator(Comparison.Types.GreaterThanOrEqual)))
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Identifier.Comparison.GreaterThanOrEqual");
        }
    }
}