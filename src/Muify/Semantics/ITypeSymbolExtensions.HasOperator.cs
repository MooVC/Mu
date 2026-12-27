namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Detects existing comparison and equality operators.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Looks for a user-defined binary operator that returns a Boolean value.
        /// </summary>
        /// <param name="symbol">The declaring type and left operand.</param>
        /// <param name="metadataName">The operator name in metadata.</param>
        /// <param name="operandType">The right operand type.</param>
        /// <returns>Whether a matching operator is declared.</returns>
        public static bool HasOperator(this ITypeSymbol symbol, string metadataName, ITypeSymbol operandType)
        {
            _ = symbol.MustNotBeNull(message: HasOperatorSymbolRequired);
            _ = metadataName.MustNotBeNullOrWhiteSpace(message: HasOperatorMetadataNameRequired);
            _ = operandType.MustNotBeNull(message: HasOperatorOperandTypeRequired);

            return symbol
                .GetMembers(metadataName)
                .OfType<IMethodSymbol>()
                .Any(method => method.IsStatic
                    && method.MethodKind == MethodKind.UserDefinedOperator
                    && method.Parameters.Length == 2
                    && method.ReturnType.SpecialType == SpecialType.System_Boolean
                    && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, symbol)
                    && SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, operandType));
        }
    }
}