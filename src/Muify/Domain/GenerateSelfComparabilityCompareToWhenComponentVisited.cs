namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateSelfComparabilityCompareToWhenComponentVisited_Resources;
    using Result = MooVC.Syntax.CSharp.Result;

    /// <summary>
    /// Generates <c>CompareTo</c> by comparing identifiers and ordering null before an entity.
    /// </summary>
    internal sealed class GenerateSelfComparabilityCompareToWhenComponentVisited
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
            return component.Metadata.Self.Comparability.IsComparable != Presence.NotApplicable
                && !component.Metadata.Self.Comparability.HasCompareTo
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
                    .WithMethods(compareTo => compareTo
                        .Accepts(parameter => parameter
                            .Named("Other")
                            .OfType((component.Name, Qualifier: @namespace), type => type.IsNullable(true)))
                        .Named("CompareTo")
                        .Returns(typeof(int), result => result.WithMode(Result.Modes.Synchronous))
                        .WithBody($"return other is null ? 1 : CompareTo(other.{component.Identifier.Name});"))
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Self.IComparable.CompareTo");
        }
    }
}