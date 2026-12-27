namespace Muify.Semantics
{
    using System;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Selects properties declared on a type.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Finds properties with a setter or init accessor.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <returns>The declared properties that can be assigned.</returns>
        public static IPropertySymbol[] GetProperties(this ITypeSymbol symbol)
        {
            _ = symbol.MustNotBeNull(message: GetPropertiesSymbolRequired);

            return GetProperties(symbol, property => property.SetMethod is object);
        }

        /// <summary>
        /// Filters the properties declared by a type.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <param name="predicate">The test applied to each property.</param>
        /// <returns>The properties that satisfy the predicate.</returns>
        public static IPropertySymbol[] GetProperties(this ITypeSymbol symbol, Func<IPropertySymbol, bool> predicate)
        {
            _ = symbol.MustNotBeNull(message: GetPropertiesSymbolRequired);
            _ = predicate.MustNotBeNull(message: GetPropertiesPredicateRequired);

            return symbol
                .GetMembers()
                .OfType<IPropertySymbol>()
                .Where(predicate)
                .ToArray();
        }
    }
}