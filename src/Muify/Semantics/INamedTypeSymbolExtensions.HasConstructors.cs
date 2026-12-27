namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Detects user-defined constructors.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Examines the instance constructors declared by a type.
        /// </summary>
        /// <param name="type">The named type to inspect.</param>
        /// <returns>Whether at least one instance constructor was explicitly declared.</returns>
        public static bool HasConstructors(this INamedTypeSymbol type)
        {
            _ = type.MustNotBeNull(message: HasConstructorsTypeRequired);

            return type.InstanceConstructors.Any(constructor => !constructor.IsImplicitlyDeclared);
        }
    }
}