namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Recognizes the serialization binder contract.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        private const string SerializationNamespace = "Mu.Serialization";
        private const string BinderInterfaceMetadataName = "IBinder";

        /// <summary>
        /// Matches the interface name and namespace against the Mu binder contract.
        /// </summary>
        /// <param name="type">The candidate interface.</param>
        /// <returns>Whether this interface is <c>Mu.Serialization.IBinder</c>.</returns>
        public static bool IsBinder(this INamedTypeSymbol type)
        {
            _ = type.MustNotBeNull(message: IsBinderTypeRequired);

            INamedTypeSymbol definition = type.OriginalDefinition;

            return definition.MetadataName == BinderInterfaceMetadataName
                && definition.ContainingNamespace.ToDisplayString() == SerializationNamespace;
        }
    }
}