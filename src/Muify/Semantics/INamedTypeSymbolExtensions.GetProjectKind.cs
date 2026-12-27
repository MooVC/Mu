namespace Muify.Semantics
{
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Muify.Service;

    /// <summary>
    /// Inspects named types to identify project roles, domain contracts and existing implementations.
    /// </summary>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Describes the role of a project record in the Mu model.
        /// </summary>
        internal enum ProjectKind
        {
            /// <summary>
            /// The record has no recognized project role.
            /// </summary>
            Undefined,

            /// <summary>
            /// The record declares a feature request.
            /// </summary>
            Feature,

            /// <summary>
            /// The record declares an aggregate unit.
            /// </summary>
            Unit,
        }

        /// <summary>
        /// Classifies a top-level record from its base classes and Muify attributes.
        /// </summary>
        /// <param name="definition">The candidate project record.</param>
        /// <returns>The recognized project role, with the unit role taking precedence.</returns>
        public static ProjectKind GetProjectKind(this INamedTypeSymbol definition)
        {
            if (!IsProjectRecord(definition))
            {
                return ProjectKind.Undefined;
            }

            INamedTypeSymbol[] attributes = definition.GetAttributes()
                .Select(attribute => attribute.AttributeClass)
                .Where(attribute => attribute is object)
                .ToArray();

            if (definition.HasAggregateBase() || attributes.Any(IsUnitRoleAttribute))
            {
                return ProjectKind.Unit;
            }

            if (definition.HasCausalBase() || attributes.Any(IsFeatureRoleAttribute))
            {
                return ProjectKind.Feature;
            }

            return ProjectKind.Undefined;
        }

        private static bool IsFeatureRoleAttribute(INamedTypeSymbol attribute)
        {
            return attribute.IsMutationalAttribute() || IsNonMutationalRoleAttribute(attribute);
        }

        private static bool IsNonMutationalRoleAttribute(INamedTypeSymbol attribute)
        {
            return attribute.Arity == 0
                && attribute.Name == $"{NonMutationalStrategy.Name}Attribute"
                && attribute.ContainingNamespace.ToDisplayString() == typeof(NonMutationalStrategy).Namespace;
        }

        private static bool IsProjectRecord(INamedTypeSymbol definition)
        {
            return definition is object
                && definition.IsRecord
                && definition.Arity == 0
                && definition.ContainingType is null;
        }

        private static bool IsUnitRoleAttribute(INamedTypeSymbol attribute)
        {
            return attribute.IsUnitAttribute()
                && attribute.ContainingNamespace.ToDisplayString() == "Muify.Domain";
        }
    }
}