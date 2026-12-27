namespace Muify.Semantics
{
    using System;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Resolves feature options by inheritance or naming convention.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Looks for an options subclass in the request assembly before trying the conventional options name.
        /// </summary>
        /// <param name="request">The feature request whose namespace is searched.</param>
        /// <returns>The matching options type, or null when no declaration matches.</returns>
        public static INamedTypeSymbol GetOptions(this INamedTypeSymbol request)
        {
            _ = request.MustNotBeNull(message: GetOptionsRequestRequired);

            INamedTypeSymbol options = request.ContainingNamespace.GetAllTypes()
                .Where(type => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, request.ContainingAssembly))
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .FirstOrDefault(type => type.HasOptionsBase());

            return options ?? request.ContainingNamespace
                .GetTypeMembers($"{request.Name}Options")
                .FirstOrDefault(type => type.Arity == 0
                    && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, request.ContainingAssembly));
        }
    }
}