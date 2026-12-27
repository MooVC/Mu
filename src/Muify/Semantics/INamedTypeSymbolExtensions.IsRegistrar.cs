namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;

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
            INamedTypeSymbol definition = type.OriginalDefinition;

            return definition.MetadataName == RegistrarInterfaceMetadataName
                && definition.ContainingNamespace.ToDisplayString() == CompositionNamespace;
        }
    }
}