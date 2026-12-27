namespace Muify.Semantics
{
    using System;
    using System.Collections.Immutable;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Discovers the invariants that constrain a feature.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Finds concrete invariant implementations for a request and aggregate.
        /// </summary>
        /// <param name="request">The feature request whose namespace is searched.</param>
        /// <param name="aggregate">The aggregate to match, or null to accept any aggregate.</param>
        /// <returns>The matching types in ordinal name order.</returns>
        public static ImmutableArray<Qualification> GetInvariants(this INamedTypeSymbol request, ITypeSymbol aggregate)
        {
            _ = request.MustNotBeNull(message: GetInvariantsRequestRequired);

            return request.ContainingNamespace
                .GetAllTypes()
                .Where(type => IsConcreteServiceType(type)
                    && type.AllInterfaces.Any(@interface => IsInvariantInterfaceForRequest(@interface, request, aggregate)))
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .Select(type => type.ToQualification())
                .ToImmutableArray();
        }

        private static bool IsInvariantInterfaceForRequest(INamedTypeSymbol @interface, INamedTypeSymbol request, ITypeSymbol aggregate)
        {
            return @interface.IsInvariant()
                && (aggregate is null || SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], aggregate))
                && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], request);
        }
    }
}