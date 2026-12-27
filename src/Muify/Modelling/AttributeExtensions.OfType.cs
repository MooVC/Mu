namespace Muify.Modelling
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using Muify.Semantics;
    using static Muify.Modelling.AttributeExtensions_Resources;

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
            _ = attribute.MustNotBeNull(message: OfTypeAttributeRequired);
            _ = type.MustNotBeNull(message: OfTypeTypeRequired);

            return attribute.OfType(type.ToSyntax());
        }
    }
}