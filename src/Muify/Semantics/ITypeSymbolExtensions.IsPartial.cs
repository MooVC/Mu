namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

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
            _ = symbol.MustNotBeNull(message: IsPartialSymbolRequired);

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