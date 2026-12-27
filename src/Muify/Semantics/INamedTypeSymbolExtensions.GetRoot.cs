namespace Muify.Semantics
{
    using System;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Discovers the root service associated with a request.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Finds a concrete implementation of the root contract for a request.
        /// </summary>
        /// <param name="request">The feature request whose namespace is searched.</param>
        /// <param name="aggregate">The aggregate to match, or null to accept any aggregate.</param>
        /// <returns>The first matching root in ordinal name order, or an unnamed qualification.</returns>
        public static Qualification GetRoot(this INamedTypeSymbol request, ITypeSymbol aggregate)
        {
            _ = request.MustNotBeNull(message: GetRootRequestRequired);

            INamedTypeSymbol implementation = request.ContainingNamespace.GetAllTypes()
                .Where(IsConcreteServiceType)
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .FirstOrDefault(type => type.AllInterfaces.Any(@interface =>
                    IsRootInterfaceForRequest(@interface, request, aggregate)));

            return implementation is null ? Qualification.Unnamed : implementation.ToQualification();
        }

        private static bool IsRootInterfaceForRequest(INamedTypeSymbol @interface, INamedTypeSymbol request, ITypeSymbol aggregate)
        {
            return @interface.OriginalDefinition.MetadataName == "IRoot`2"
                && @interface.ContainingNamespace.ToDisplayString() == "Mu.Modelling.Services"
                && (aggregate is null || SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], aggregate))
                && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], request);
        }
    }
}