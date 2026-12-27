namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Detects existing comparison methods.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        private const string CompareToMethodName = "CompareTo";

        /// <summary>
        /// Searches the type and its bases for a compatible instance method named <c>CompareTo</c>.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <param name="parameterType">The expected comparison parameter type.</param>
        /// <returns>Whether a non-private method accepts the operand and returns an integer.</returns>
        public static bool HasCompareTo(this ITypeSymbol symbol, ITypeSymbol parameterType)
        {
            _ = symbol.MustNotBeNull(message: HasCompareToSymbolRequired);
            _ = parameterType.MustNotBeNull(message: HasCompareToParameterTypeRequired);

            ITypeSymbol current = symbol;

            while (current is object)
            {
                if (current
                    .GetMembers(CompareToMethodName)
                    .OfType<IMethodSymbol>()
                    .Any(method => IsCompatibleCompareToMethod(method, parameterType)))
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        private static bool IsCompatibleCompareToMethod(IMethodSymbol method, ITypeSymbol parameterType)
        {
            return method.DeclaredAccessibility != Accessibility.Private
                && !method.IsStatic
                && method.Parameters.Length == 1
                && method.ReturnType.SpecialType == SpecialType.System_Int32
                && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, parameterType);
        }
    }
}