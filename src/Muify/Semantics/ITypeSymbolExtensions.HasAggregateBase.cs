namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Recognizes aggregate inheritance.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        private const string AggregateName = "Aggregate";
        private const string StateNamespace = "Mu.Modelling.State";

        /// <summary>
        /// Examines the base types of a unit declaration.
        /// </summary>
        /// <param name="definition">The candidate unit type.</param>
        /// <returns>Whether the declaration derives from <c>Mu.Modelling.State.Aggregate</c>.</returns>
        public static bool HasAggregateBase(this ITypeSymbol definition)
        {
            _ = definition.MustNotBeNull(message: HasAggregateBaseDefinitionRequired);

            ITypeSymbol current = definition.BaseType;

            while (current is object)
            {
                if (current.Name == AggregateName
                    && current.ContainingNamespace.ToDisplayString() == StateNamespace)
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }
    }
}