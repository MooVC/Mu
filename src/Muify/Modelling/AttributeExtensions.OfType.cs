namespace Muify.Modelling
{
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using Muify.Semantics;

    /// <summary>
    /// Maps Roslyn types to model attributes.
    /// </summary>
    internal static partial class AttributeExtensions
    {
        /// <summary>
        /// Sets the declared type of an attribute.
        /// </summary>
        /// <param name="attribute">The model attribute to update.</param>
        /// <param name="type">The Roslyn type of the corresponding property.</param>
        /// <returns>The attribute with its type expressed as C# syntax.</returns>
        public static Attribute OfType(this Attribute attribute, ITypeSymbol type)
        {
            return attribute.OfType(type.ToSyntax());
        }
    }
}