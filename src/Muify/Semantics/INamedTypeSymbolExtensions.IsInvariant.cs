namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Recognizes the invariant contract.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        private const string IntegrityNamespace = "Mu.Modelling.Integrity";

        /// <summary>
        /// Inspects the generic interface definition for an invariant.
        /// </summary>
        /// <param name="type">The candidate interface.</param>
        /// <returns>Whether the type is the two-argument <c>IInvariant</c> interface from Mu.</returns>
        public static bool IsInvariant(this INamedTypeSymbol type)
        {
            _ = type.MustNotBeNull(message: IsInvariantTypeRequired);

            INamedTypeSymbol definition = type.OriginalDefinition;

            return definition.MetadataName == "IInvariant`2"
                && definition.ContainingNamespace.ToDisplayString() == IntegrityNamespace;
        }
    }
}