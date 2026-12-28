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
    /// Discovers policies for a feature's committed fact.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Finds concrete policies declared in the feature namespace or its descendants.
        /// </summary>
        /// <param name="request">The request that owns the feature namespace.</param>
        /// <param name="fact">The fact raised by the mutation, possibly still awaiting generation.</param>
        /// <param name="identity">The identity type of the aggregate.</param>
        /// <returns>Accessible matching policy types in ordinal name order.</returns>
        public static ImmutableArray<Qualification> GetPolicies(this INamedTypeSymbol request, ITypeSymbol fact, ITypeSymbol identity)
        {
            _ = request.MustNotBeNull(message: GetPoliciesRequestRequired);
            _ = fact.MustNotBeNull(message: GetPoliciesFactRequired);
            _ = identity.MustNotBeNull(message: GetPoliciesIdentityRequired);

            return request.ContainingNamespace
                .GetAllTypes()
                .Where(type => IsConcreteServiceType(type)
                    && IsAccessible(type)
                    && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, request.ContainingAssembly)
                    && type.AllInterfaces.Any(contract => IsPolicyFor(contract, fact, identity)))
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .Select(type => type.ToQualification())
                .ToImmutableArray();
        }

        private static bool IsPolicyFor(INamedTypeSymbol contract, ITypeSymbol fact, ITypeSymbol identity)
        {
            if (contract.OriginalDefinition.MetadataName != "IPolicy`2"
                || contract.ContainingType is object
                || contract.ContainingNamespace.ToDisplayString() != "Mu.Communications.PubSub"
                || !SymbolEqualityComparer.Default.Equals(contract.TypeArguments[1], identity))
            {
                return false;
            }

            ITypeSymbol published = contract.TypeArguments[0];

            // Before Muify emits the fact, Roslyn reports separate error symbols for the
            // mutation attribute and the policy's type argument. Never match a bound namesake.
            return fact.TypeKind == TypeKind.Error
                ? published.TypeKind == TypeKind.Error && published.Name == fact.Name
                : SymbolEqualityComparer.Default.Equals(published, fact);
        }
    }
}