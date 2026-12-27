namespace Muify.Semantics
{
    using System.Linq;
    using Microsoft.CodeAnalysis;

    /// <content>
    /// Detects types that register their own dependencies.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Checks for an inherited or directly implemented registrar contract.
        /// </summary>
        /// <param name="type">The named type to inspect.</param>
        /// <returns>Whether the type implements <c>Mu.Composition.IRegistrar</c>.</returns>
        public static bool HasRegistrar(this INamedTypeSymbol type)
        {
            return type.AllInterfaces.Any(@interface => @interface.IsRegistrar());
        }
    }
}