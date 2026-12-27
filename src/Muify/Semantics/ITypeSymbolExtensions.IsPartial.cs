namespace Muify.Semantics
{
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    /// <content>
    /// Checks whether generated code can extend a declaration.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Looks for a partial modifier on any source declaration of the type.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <returns>Whether a partial declaration was found.</returns>
        public static bool IsPartial(this ITypeSymbol symbol)
        {
            return symbol
                .DeclaringSyntaxReferences
                .Select(syntax => syntax.GetSyntax())
                .OfType<BaseTypeDeclarationSyntax>()
                .Any(HasPartialModifier);
        }

        private static bool HasPartialModifier(BaseTypeDeclarationSyntax syntax)
        {
            return syntax.Modifiers.Any(SyntaxKind.PartialKeyword);
        }
    }
}