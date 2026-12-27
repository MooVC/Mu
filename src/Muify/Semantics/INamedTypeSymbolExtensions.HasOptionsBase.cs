namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Recognizes configuration options by inheritance.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Walks the base types of a candidate options class.
        /// </summary>
        /// <param name="options">The candidate options type.</param>
        /// <returns>Whether the class derives from <c>Mu.Configuration.Options</c>.</returns>
        public static bool HasOptionsBase(this INamedTypeSymbol options)
        {
            _ = options.MustNotBeNull(message: HasOptionsBaseOptionsRequired);

            INamedTypeSymbol current = options.BaseType;

            while (current is object)
            {
                if (IsConfigurationOptionsType(current))
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        private static bool IsConfigurationOptionsType(INamedTypeSymbol type)
        {
            return type.MetadataName == "Options"
                && type.ContainingType is null
                && type.ContainingNamespace.ToDisplayString() == "Mu.Configuration";
        }
    }
}