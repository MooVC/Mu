namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Recognizes the service registration contract.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        private const string CompositionNamespace = "Mu.Composition";
        private const string RegistrarInterfaceMetadataName = "IRegistrar";

        /// <summary>
        /// Matches the interface name and namespace against the Mu registrar contract.
        /// </summary>
        /// <param name="type">The candidate interface.</param>
        /// <returns>Whether this is <c>Mu.Composition.IRegistrar</c>.</returns>
        public static bool IsRegistrar(this INamedTypeSymbol type)
        {
            _ = type.MustNotBeNull(message: IsRegistrarTypeRequired);

            INamedTypeSymbol definition = type.OriginalDefinition;

            return definition.MetadataName == RegistrarInterfaceMetadataName
                && definition.ContainingNamespace.ToDisplayString() == CompositionNamespace;
        }
    }
}