namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Checks whether an operand supports ordering.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Searches the implemented interfaces for a generic comparison contract.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <param name="comparedType">The expected comparison operand type.</param>
        /// <returns>Whether the type implements <c>IComparable</c> for that operand.</returns>
        public static bool ImplementsComparableTo(this ITypeSymbol symbol, ITypeSymbol comparedType)
        {
            _ = symbol.MustNotBeNull(message: ImplementsComparableToSymbolRequired);
            _ = comparedType.MustNotBeNull(message: ImplementsComparableToComparedTypeRequired);

            return symbol is INamedTypeSymbol named
                && named.AllInterfaces.Any(@interface => @interface.IsComparableTo(comparedType));
        }
    }
}