namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateEqualsOverrideWhenComponentVisited_Resources;
    using Result = MooVC.Syntax.CSharp.Result;

    /// <summary>
    /// Generates an <c>Equals(object)</c> override that delegates to typed equality for matching entities.
    /// </summary>
    internal sealed class GenerateEqualsOverrideWhenComponentVisited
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
            if (component.Metadata.HasEqualsOverride || component.Identifier.IsUndefined)
            {
                yield break;
            }

            var content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Named(component.Name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithMethods(equals => equals
                        .Accepts(parameter => parameter
                            .Named("Obj")
                            .OfType(typeof(object)))
                        .Named("Equals")
                        .Returns(typeof(bool), result => result.WithMode(Result.Modes.Synchronous))
                        .WithBody($"return obj is {component.Name} other && Equals(other);")
                        .WithExtensibility(Modifiers.Override))
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Equals");
        }
    }
}