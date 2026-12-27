namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateGetHashCodeOverrideWhenComponentVisited_Resources;
    using Result = MooVC.Syntax.CSharp.Result;

    /// <summary>
    /// Generates a hash code from the identity property of an entity.
    /// </summary>
    internal sealed class GenerateGetHashCodeOverrideWhenComponentVisited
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
            if (component.Metadata.HasGetHashCodeOverride || component.Identifier.IsUndefined)
            {
                yield break;
            }

            Symbol hashCode = (Name: "HashCode", Qualifier: "System");

            var content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Named(component.Name)
                    .WithExtensibility(Modifiers.Implicit)
                    .WithMethods(getHashCode => getHashCode
                        .Named("GetHashCode")
                        .Returns(typeof(int), result => result.WithMode(Result.Modes.Synchronous))
                        .WithBody($"return {hashCode.ToSnippet(Configuration.Options)}.Combine({component.Identifier.Name});")
                        .WithExtensibility(Modifiers.Override))
                    .WithScope(Scopes.Unspecified))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.GetHashCode");
        }
    }
}