namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;

    /// <content>
    /// Builds a syntax symbol from a type name and namespace.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Converts the simple type name and its namespace without expanding type arguments.
        /// </summary>
        /// <param name="type">The type to convert.</param>
        /// <returns>The syntax symbol for the name.</returns>
        internal static Symbol ToSymbol(this ITypeSymbol type)
        {
            if (type.ContainingNamespace is null || type.ContainingNamespace.IsGlobalNamespace)
            {
                return Symbol.Undefined.Named(type.Name);
            }

            return Symbol.Undefined.Named((type.Name, Qualifier: type.ContainingNamespace.ToDisplayString()));
        }
    }
}