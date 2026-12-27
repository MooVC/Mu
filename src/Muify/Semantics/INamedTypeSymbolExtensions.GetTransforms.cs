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
    /// Discovers transformations for an aggregate and fact pair.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Finds concrete implementations of the transform contract.
        /// </summary>
        /// <param name="request">The feature request whose namespace is searched.</param>
        /// <param name="aggregate">The aggregate to match, or null to accept any aggregate.</param>
        /// <param name="fact">The fact type to match, or null to accept any fact type.</param>
        /// <returns>The matching types in ordinal name order.</returns>
        public static ImmutableArray<Qualification> GetTransforms(this INamedTypeSymbol request, ITypeSymbol aggregate, ITypeSymbol fact)
        {
            _ = request.MustNotBeNull(message: GetTransformsRequestRequired);

            return request
                .ContainingNamespace
                .GetAllTypes()
                .Where(type => IsConcreteServiceType(type)
                    && type.AllInterfaces.Any(@interface => IsTransformInterfaceForTypes(@interface, aggregate, fact)))
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .Select(type => type.ToQualification())
                .ToImmutableArray();
        }

        private static bool IsTransformInterfaceForTypes(INamedTypeSymbol @interface, ITypeSymbol aggregate, ITypeSymbol fact)
        {
            return @interface.IsTransform()
                && (aggregate is null || SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], aggregate))
                && (fact is null || SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], fact));
        }
    }
}