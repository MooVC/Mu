namespace Muify.Semantics
{
    using System.Linq;
    using Microsoft.CodeAnalysis;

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
            return type.InstanceConstructors.Any(constructor => !constructor.IsImplicitlyDeclared);
        }
    }
}