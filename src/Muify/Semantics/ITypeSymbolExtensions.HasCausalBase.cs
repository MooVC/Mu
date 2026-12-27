namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;

    /// <content>
    /// Recognizes requests derived from the causal base class.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Examines the base types of a project record.
        /// </summary>
        /// <param name="definition">The candidate record.</param>
        /// <returns>Whether the declaration derives from <c>Mu.Modelling.Behavior.Causal</c>.</returns>
        public static bool HasCausalBase(this ITypeSymbol definition)
        {
            ITypeSymbol current = definition?.BaseType;

            while (current is object)
            {
                if (current.Name == "Causal" && current.ContainingNamespace.ToDisplayString() == BehaviorNamespace)
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }
    }
}