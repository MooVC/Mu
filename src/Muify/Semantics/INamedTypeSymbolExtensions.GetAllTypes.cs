namespace Muify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Traverses nested type declarations.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Enumerates a type and the types declared inside it.
        /// </summary>
        /// <param name="type">The named type to inspect.</param>
        /// <returns>The nested types recursively, followed by the declaring type.</returns>
        public static IEnumerable<INamedTypeSymbol> GetAllTypes(this INamedTypeSymbol type)
        {
            _ = type.MustNotBeNull(message: GetAllTypesTypeRequired);

            INamedTypeSymbol[] types = type
                .GetTypeMembers()
                .SelectMany(member => member.GetAllTypes())
                .ToArray();

            return types.Concat(new[] { type });
        }
    }
}