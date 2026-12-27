namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateIdentifierEqualityEquatableInterfaceWhenComponentVisited_Resources;

    /// <summary>
    /// Adds <c>IEquatable&lt;TIdentifier&gt;</c> so an entity can be compared directly to an identifier.
    /// </summary>
    internal sealed class GenerateIdentifierEqualityEquatableInterfaceWhenComponentVisited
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
            if (component.Metadata.Identifier.Equality.IsEquatable || component.Identifier.IsUndefined)
            {
                yield break;
            }

            var identifer = component.Identifier.Type.ToSnippet(Configuration.Options.Types);

            var content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .DerivesFrom((Name: $"IEquatable<{identifer}>", Qualifier: "System"))
                    .Named(component.Name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Identifier.IEquatable");
        }
    }
}