namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;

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
            INamedTypeSymbol definition = type.OriginalDefinition;

            return definition.MetadataName == "ITransform`2"
                && definition.ContainingNamespace.ToDisplayString() == ServicesNamespace;
        }
    }
}