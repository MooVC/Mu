namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Recognizes Mu request base classes.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        private const int CreationalOrQueryBaseArity = 1;
        private const int TransitionalBaseArity = 2;

        /// <summary>
        /// Finds the first creation, transition or query base in the inheritance chain.
        /// </summary>
        /// <param name="request">The feature request to inspect.</param>
        /// <returns>The feature base type, or null when no recognized base exists.</returns>
        public static INamedTypeSymbol GetFeatureBase(this ITypeSymbol request)
        {
            _ = request.MustNotBeNull(message: GetFeatureBaseRequestRequired);

            INamedTypeSymbol current = request.BaseType;

            while (current is object)
            {
                if (IsFeatureBaseType(current))
                {
                    return current;
                }

                current = current.BaseType;
            }

            return default;
        }

        private static bool IsCreationalOrQueryBase(INamedTypeSymbol type)
        {
            return (type.Name == "Creational" || type.Name == "Query") && type.Arity == CreationalOrQueryBaseArity;
        }

        private static bool IsFeatureBaseType(INamedTypeSymbol type)
        {
            if (type.Arity != CreationalOrQueryBaseArity && type.Arity != TransitionalBaseArity)
            {
                return false;
            }

            return type.ContainingNamespace.ToDisplayString() == BehaviorNamespace
                && (IsCreationalOrQueryBase(type) || IsTransitionalBase(type));
        }

        private static bool IsTransitionalBase(INamedTypeSymbol type)
        {
            return type.Name == "Transitional" && type.Arity == TransitionalBaseArity;
        }
    }
}