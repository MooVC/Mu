namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateIdentifierComparabilityCompareToWhenComponentVisited_Resources;
    using Result = MooVC.Syntax.CSharp.Result;

    /// <summary>
    /// Generates <c>CompareTo</c> using the default comparer for the identifier type.
    /// </summary>
    internal sealed class GenerateIdentifierComparabilityCompareToWhenComponentVisited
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
                && !component.Metadata.Identifier.Comparability.HasCompareTo
                && !component.Identifier.IsUndefined;
        }

        private static IEnumerable<File> Generate(Component component, Qualifier @namespace)
        {
            if (!CanGenerate(component))
            {
                yield break;
            }

            Symbol comparer = Symbol.Undefined
                .Named((Name: "Comparer", Qualifier: "System.Collections.Generic"))
                .WithArguments(component.Identifier.Type);

            var content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Named(component.Name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithMethods(compareTo => compareTo
                        .Accepts(parameter => parameter
                            .Named("Other")
                            .OfType(component.Identifier.Type))
                        .Named("CompareTo")
                        .Returns(typeof(int), result => result.WithMode(Result.Modes.Synchronous))
                        .WithBody($"return {comparer.ToSnippet(Configuration.Options)}.Default.Compare({component.Identifier.Name}, other);"))
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Identifier.IComparable.CompareTo");
        }
    }
}