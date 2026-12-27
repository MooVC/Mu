namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;
    using Muify.Domain;

    /// <content>
    /// Recognizes the property identity marker.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Checks the attribute type against the Muify identity attribute name.
        /// </summary>
        /// <param name="symbol">The candidate attribute type.</param>
        /// <returns>Whether this is an identity marker.</returns>
        public static bool IsIdentityAttribute(this ITypeSymbol symbol)
        {
            return symbol != null
                && (symbol.Name == $"{IdentityAttributeStrategy.Name}Attribute"
                 || symbol.ToDisplayString() == $"Muify.Domain.{IdentityAttributeStrategy.Name}Attribute");
        }
    }
}