namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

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
            _ = type.MustNotBeNull(message: HasRegistrarTypeRequired);

            return type.AllInterfaces.Any(@interface => @interface.IsRegistrar());
        }
    }
}