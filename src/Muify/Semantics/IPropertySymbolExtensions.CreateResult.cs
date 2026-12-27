namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using Muify.Modelling;

    /// <summary>
    /// Maps properties on a result record to feature output members.
    /// </summary>
    internal static partial class IPropertySymbolExtensions
    {
        /// <summary>
        /// Appends a result member with the property name and type.
        /// </summary>
        /// <param name="result">The source property.</param>
        /// <param name="feature">The feature to extend.</param>
        /// <returns>The feature with the additional result member.</returns>
        public static Feature CreateResult(this IPropertySymbol result, Feature feature)
        {
            return feature.Returning(member => member
                .Named(result.Name)
                .OfType(result.Type));
        }
    }
}