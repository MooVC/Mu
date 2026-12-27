namespace Muify.Semantics
{
    using System.Linq;
    using Microsoft.CodeAnalysis;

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
            return type.AllInterfaces.Any(@interface => @interface.IsBinder());
        }
    }
}