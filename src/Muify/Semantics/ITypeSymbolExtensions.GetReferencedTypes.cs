namespace Muify.Semantics
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Finds property types under the declaring namespace prefix.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Examines the types of properties that have a setter or init accessor.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <returns>Distinct property types whose namespace starts with the declaring namespace.</returns>
        public static IEnumerable<ITypeSymbol> GetReferencedTypes(this ITypeSymbol symbol)
        {
            _ = symbol.MustNotBeNull(message: GetReferencedTypesSymbolRequired);

            string root = symbol.ContainingNamespace.ToDisplayString(format: SymbolDisplayFormat.FullyQualifiedFormat);

            return symbol
                .GetProperties()
                .Select(property => property.Type)
                .Where(type => type.ContainingNamespace?
                    .ToDisplayString(format: SymbolDisplayFormat.FullyQualifiedFormat)
                    .StartsWith(root, StringComparison.Ordinal) == true)
                .GroupBy(property => property.ToDisplayString())
                .Select(group => group.First());
        }
    }
}