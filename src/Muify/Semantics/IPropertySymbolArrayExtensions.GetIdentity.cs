namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Semantics.IPropertySymbolArrayExtensions_Resources;
    using Attribute = Mu.Modelling.Attribute;

    /// <summary>
    /// Finds the property that identifies an entity.
    /// </summary>
    internal static partial class IPropertySymbolArrayExtensions
    {
        /// <summary>
        /// Selects the first property marked with the identity attribute.
        /// </summary>
        /// <param name="properties">The properties to inspect in order.</param>
        /// <param name="identity">The matching property, or null if no property is marked.</param>
        /// <returns>The identity attribute model, or the undefined attribute if there is no match.</returns>
        public static Attribute GetIdentity(this IPropertySymbol[] properties, out IPropertySymbol identity)
        {
            _ = properties.MustNotContainNull(message: GetIdentityPropertiesRequired);

            identity = properties.FirstOrDefault(property => property
                .GetAttributes()
                .Any(attribute => attribute.AttributeClass.IsIdentityAttribute()));

            if (identity is null)
            {
                return Attribute.Undefined;
            }

            return Attribute.Undefined.From(identity);
        }
    }
}