namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Renders type references, including arrays and nullable annotations.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Converts a type and its element or generic argument types to C# syntax.
        /// </summary>
        /// <param name="type">The type to convert.</param>
        /// <returns>The syntax symbol with its array shape and nullability.</returns>
        public static Symbol ToSyntax(this ITypeSymbol type)
        {
            _ = type.MustNotBeNull(message: ToSyntaxTypeRequired);

            Symbol symbol;

            if (type is IArrayTypeSymbol array)
            {
                symbol = array.ElementType
                    .ToSyntax()
                    .IsArray(true);
            }
            else if (type is INamedTypeSymbol named)
            {
                symbol = named.ToSyntax();
            }
            else
            {
                symbol = type.ToSymbol();
            }

            return symbol.IsNullable(type.NullableAnnotation == NullableAnnotation.Annotated);
        }
    }
}