namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;
    using Muify.Domain;

    /// <content>
    /// Recognizes the generic unit marker.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Checks whether an attribute names a unit and supplies one type argument.
        /// </summary>
        /// <param name="symbol">The candidate attribute type.</param>
        /// <returns>Whether the symbol denotes a unit attribute.</returns>
        public static bool IsUnitAttribute(this INamedTypeSymbol symbol)
        {
            return symbol != null
                && symbol.TypeArguments.Length == 1
                && (symbol.Name == $"{UnitAttributeStrategy.Name}Attribute"
                 || symbol.OriginalDefinition.ToDisplayString() == $"Muify.Domain.{UnitAttributeStrategy.Name}Attribute<TIdentity>");
        }
    }
}