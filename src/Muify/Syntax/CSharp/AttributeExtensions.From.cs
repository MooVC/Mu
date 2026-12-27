namespace Muify.Syntax.CSharp
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using Muify.Semantics;
    using static Muify.Syntax.CSharp.AttributeExtensions_Resources;

    /// <summary>
    /// Converts Roslyn property declarations into model attributes.
    /// </summary>
    internal static partial class AttributeExtensions
    {
        /// <summary>
        /// Copies a property name and type into an attribute.
        /// </summary>
        /// <param name="attribute">The attribute to populate.</param>
        /// <param name="property">The source property.</param>
        /// <returns>The populated attribute.</returns>
        public static Attribute From(this Attribute attribute, IPropertySymbol property)
        {
            _ = attribute.MustNotBeNull(message: FromAttributeRequired);
            _ = property.MustNotBeNull(message: FromPropertyRequired);

            return attribute
                .Named(property.Name)
                .OfType(property.Type.ToSyntax());
        }
    }
}