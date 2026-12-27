namespace Muify.Domain
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateIdentifierEqualityEqualsWhenComponentVisited_Resources;
    using Result = MooVC.Syntax.CSharp.Result;

    /// <summary>
    /// Generates <c>Equals</c> using the default equality comparer for the identifier type.
    /// </summary>
    internal sealed class GenerateIdentifierEqualityEqualsWhenComponentVisited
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
            if (component.Metadata.Identifier.Equality.HasEquatable || component.Identifier.IsUndefined)
            {
                yield break;
            }

            Symbol comparer = Symbol.Undefined
                .Named((Name: "EqualityComparer", Qualifier: "System.Collections.Generic"))
                .WithArguments(component.Identifier.Type);

            var content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Named(component.Name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithMethods(equals => equals
                        .Accepts(parameter => parameter
                            .Named("Other")
                            .OfType(component.Identifier.Type))
                        .Named("Equals")
                        .Returns(typeof(bool), result => result.WithMode(Result.Modes.Synchronous))
                        .WithBody($"return {comparer.ToSnippet(Configuration.Options)}.Default.Equals({component.Identifier.Name}, other);"))
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Identifier.IEquatable.Equals");
        }
    }
}