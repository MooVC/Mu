namespace Muify.Semantics
{
    using System;
    using System.Collections.Immutable;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;

    /// <content>
    /// Locates registration classes in a namespace.
    /// </content>
    internal static partial class INamespaceSymbolExtensions
    {
        /// <summary>
        /// Finds non-generic classes that implement the registrar contract.
        /// </summary>
        /// <param name="namespace">The namespace to search.</param>
        /// <param name="includeDescendants">Whether to include nested types and child namespaces.</param>
        /// <returns>Distinct registrar names in ordinal order.</returns>
        public static ImmutableArray<Qualification> GetRegistrars(this INamespaceSymbol @namespace, bool includeDescendants = false)
        {
            return (includeDescendants ? @namespace.GetAllTypes() : @namespace.GetTypeMembers())
                .Where(type => type.TypeKind == TypeKind.Class && !type.IsGenericType
                    && type.AllInterfaces.Any(@interface => @interface.IsRegistrar()))
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .Select(type => type.ToQualification())
                .Distinct()
                .ToImmutableArray();
        }
    }
}