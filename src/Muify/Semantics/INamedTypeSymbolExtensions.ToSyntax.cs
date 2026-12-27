namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;

    /// <content>
    /// Renders the generic arguments of named types.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Converts a named type and each of its type arguments to syntax.
        /// </summary>
        /// <param name="type">The named type to convert.</param>
        /// <returns>The symbol with its type arguments in declaration order.</returns>
        internal static Symbol ToSyntax(this INamedTypeSymbol type)
        {
            var symbol = type.ToSymbol();

            foreach (ITypeSymbol argument in type.TypeArguments)
            {
                symbol = symbol.WithArguments(argument.ToSyntax());
            }

            return symbol;
        }
    }
}