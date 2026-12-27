namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using Muify.Modelling;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Builds model components for value records.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Maps the properties of a value type to component attributes.
        /// </summary>
        /// <param name="value">The value declaration to model.</param>
        /// <returns>The value component and its available binding metadata.</returns>
        public static Component CatalogValue(this ITypeSymbol value)
        {
            _ = value.MustNotBeNull(message: CatalogValueValueRequired);

            IPropertySymbol[] properties = value.GetProperties();

            Component component = Component.Undefined
                .AttributedWith(properties)
                .Named(value.Name);

            return value.IsPartial() || (value is INamedTypeSymbol binder && binder.HasBinder())
                ? component.WithMetadata(metadata => metadata
                    .HasBinder(value is INamedTypeSymbol named && named.HasBinder())
                    .WithCharacteristics(value.GetCharacteristics()))
                : component;
        }
    }
}