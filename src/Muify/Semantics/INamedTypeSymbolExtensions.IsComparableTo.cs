namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;

    /// <content>
    /// Matches closed generic comparison interfaces.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        private const string ComparableInterfaceMetadataName = "IComparable`1";
        private const string SystemNamespaceName = "System";

        /// <summary>
        /// Checks the type argument of a generic comparison contract.
        /// </summary>
        /// <param name="symbol">The candidate interface.</param>
        /// <param name="comparedType">The expected comparison operand type.</param>
        /// <returns>Whether this is the generic <c>IComparable</c> interface for the requested operand.</returns>
        public static bool IsComparableTo(this INamedTypeSymbol symbol, ITypeSymbol comparedType)
        {
            INamedTypeSymbol definition = symbol.OriginalDefinition;

            return definition.MetadataName == ComparableInterfaceMetadataName
                && definition.ContainingNamespace.ToDisplayString() == SystemNamespaceName
                && symbol.TypeArguments.Length == 1
                && SymbolEqualityComparer.Default.Equals(symbol.TypeArguments[0], comparedType);
        }
    }
}