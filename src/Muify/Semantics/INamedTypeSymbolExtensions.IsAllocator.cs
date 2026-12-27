namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Matches allocator contracts to unit identities.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        private const string AllocatorMetadataName = "IAllocator`1";

        /// <summary>
        /// Checks the generic allocator interface and its identity argument.
        /// </summary>
        /// <param name="type">The candidate interface.</param>
        /// <param name="identityType">The expected identity type, or null for the default unit identity.</param>
        /// <returns>Whether the contract allocates the specified identity.</returns>
        public static bool IsAllocator(this INamedTypeSymbol type, ITypeSymbol identityType)
        {
            _ = type.MustNotBeNull(message: IsAllocatorTypeRequired);

            if (!IsAllocatorInterfaceType(type))
            {
                return false;
            }

            return identityType is null
                ? Unit.Undefined.Identity.Equals(type.TypeArguments[0].ToQualification())
                : SymbolEqualityComparer.Default.Equals(type.TypeArguments[0], identityType);
        }

        private static bool IsAllocatorInterfaceType(INamedTypeSymbol type)
        {
            INamedTypeSymbol definition = type.OriginalDefinition;

            return definition.MetadataName == AllocatorMetadataName
                && definition.ContainingNamespace.ToDisplayString() == ServicesNamespace
                && type.TypeArguments.Length != 0;
        }
    }
}