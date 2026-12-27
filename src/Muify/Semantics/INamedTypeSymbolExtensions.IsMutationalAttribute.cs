namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;
    using Muify.Service;

    /// <content>
    /// Recognizes attributes that associate a feature with a fact.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Checks a request attribute for a mutation role.
        /// </summary>
        /// <param name="attribute">The candidate attribute type.</param>
        /// <returns>Whether the attribute marks a creation or transition request.</returns>
        public static bool IsMutationalAttribute(this INamedTypeSymbol attribute)
        {
            INamedTypeSymbol definition = attribute?.OriginalDefinition;

            return definition is object
                && definition.TypeArguments.Length == 1
                && definition.ContainingNamespace.ToDisplayString() == typeof(CreationalAttributeStrategy).Namespace
                && (definition.Name == $"{CreationalAttributeStrategy.Name}Attribute"
                 || definition.Name == $"{TransitionalAttributeStrategy.Name}Attribute");
        }
    }
}