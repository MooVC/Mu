namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Detects declared implicit conversions.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        private const string ImplicitConversionMetadataName = "op_Implicit";

        /// <summary>
        /// Looks for an implicit operator that converts the source type to the target type.
        /// </summary>
        /// <param name="symbol">The source type that declares the operator.</param>
        /// <param name="targetType">The conversion destination.</param>
        /// <returns>Whether a matching conversion is declared.</returns>
        public static bool HasImplicitConversionTo(this ITypeSymbol symbol, ITypeSymbol targetType)
        {
            _ = symbol.MustNotBeNull(message: HasImplicitConversionToSymbolRequired);
            _ = targetType.MustNotBeNull(message: HasImplicitConversionToTargetTypeRequired);

            return symbol
                .GetMembers(ImplicitConversionMetadataName)
                .OfType<IMethodSymbol>()
                .Any(method => method.IsStatic
                    && method.MethodKind == MethodKind.Conversion
                    && method.Parameters.Length == 1
                    && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, symbol)
                    && SymbolEqualityComparer.Default.Equals(method.ReturnType, targetType));
        }
    }
}