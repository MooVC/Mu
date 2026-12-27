namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Recognizes the aggregate transformation contract.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        private const string ServicesNamespace = "Mu.Modelling.Services";

        /// <summary>
        /// Inspects the generic interface definition for a transform.
        /// </summary>
        /// <param name="type">The candidate interface.</param>
        /// <returns>Whether the type is the two-argument <c>ITransform</c> interface from Mu.</returns>
        public static bool IsTransform(this INamedTypeSymbol type)
        {
            _ = type.MustNotBeNull(message: IsTransformTypeRequired);

            INamedTypeSymbol definition = type.OriginalDefinition;

            return definition.MetadataName == "ITransform`2"
                && definition.ContainingNamespace.ToDisplayString() == ServicesNamespace;
        }
    }
}