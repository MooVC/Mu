namespace Muify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamespaceSymbolExtensions_Resources;

    /// <summary>
    /// Discovers declarations and registrars within a namespace hierarchy.
    /// </summary>
    internal static partial class INamespaceSymbolExtensions
    {
        /// <summary>
        /// Recursively enumerates types declared in a namespace.
        /// </summary>
        /// <param name="namespace">The namespace at which to start traversal.</param>
        /// <returns>Top-level and nested types in this namespace and all child namespaces.</returns>
        public static IEnumerable<INamedTypeSymbol> GetAllTypes(this INamespaceSymbol @namespace)
        {
            _ = @namespace.MustNotBeNull(message: GetAllTypesNamespaceRequired);

            return @namespace
                .GetTypeMembers()
                .SelectMany(type => type.GetAllTypes())
                .Concat(@namespace
                    .GetNamespaceMembers()
                    .SelectMany(member => member.GetAllTypes()));
        }
    }
}