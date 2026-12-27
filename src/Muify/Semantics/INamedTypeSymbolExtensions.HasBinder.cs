namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Detects types that supply their own serialization bindings.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Checks the full set of implemented interfaces.
        /// </summary>
        /// <param name="type">The named type to inspect.</param>
        /// <returns>Whether the type implements <c>Mu.Serialization.IBinder</c>.</returns>
        public static bool HasBinder(this INamedTypeSymbol type)
        {
            _ = type.MustNotBeNull(message: HasBinderTypeRequired);

            return type.AllInterfaces.Any(@interface => @interface.IsBinder());
        }
    }
}