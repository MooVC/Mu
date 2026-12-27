namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Determines which ordering members need to be generated.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        private const string GreaterThanOperatorMetadataName = "op_GreaterThan";
        private const string GreaterThanOrEqualOperatorMetadataName = "op_GreaterThanOrEqual";
        private const string LessThanOperatorMetadataName = "op_LessThan";
        private const string LessThanOrEqualOperatorMetadataName = "op_LessThanOrEqual";

        /// <summary>
        /// Checks the comparison contract, method and ordering operators for a component.
        /// </summary>
        /// <param name="symbol">The component type.</param>
        /// <param name="type">The other operand type.</param>
        /// <param name="identity">The identity type used to establish ordering support, when different from the operand.</param>
        /// <returns>The available comparison members, or an out-of-scope result when ordering is unsupported.</returns>
        public static Component.Semantics.Comparability GetComparability(this ITypeSymbol symbol, ITypeSymbol type, ITypeSymbol identity = null)
        {
            _ = symbol.MustNotBeNull(message: GetComparabilitySymbolRequired);
            _ = type.MustNotBeNull(message: GetComparabilityTypeRequired);

            ITypeSymbol comparable = identity ?? type;

            if (!comparable.ImplementsComparableTo(comparable))
            {
                return Component.Semantics.Comparability.OutOfScope;
            }

            Presence isComparable = symbol.ImplementsComparableTo(type)
                ? Presence.Present
                : Presence.Missing;

            return Component.Semantics.Comparability.OutOfScope
                .HasCompareTo(symbol.HasCompareTo(type))
                .HasGreaterThanOperator(symbol.HasOperator(GreaterThanOperatorMetadataName, type))
                .HasGreaterThanOrEqualOperator(symbol.HasOperator(GreaterThanOrEqualOperatorMetadataName, type))
                .HasLessThanOperator(symbol.HasOperator(LessThanOperatorMetadataName, type))
                .HasLessThanOrEqualOperator(symbol.HasOperator(LessThanOrEqualOperatorMetadataName, type))
                .IsComparable(isComparable);
        }
    }
}