namespace Muify.Modelling
{
    using System.Collections.Generic;
    using Microsoft.CodeAnalysis;
    using MooVC;
    using Mu.Modelling;

    /// <summary>
    /// Maps Roslyn properties to domain component attributes.
    /// </summary>
    internal static partial class ComponentExtensions
    {
        /// <summary>
        /// Adds an attribute for each property, preserving its name and type.
        /// </summary>
        /// <param name="component">The component to extend.</param>
        /// <param name="properties">The properties to include.</param>
        /// <returns>The component with the additional attributes.</returns>
        public static Component AttributedWith(this Component component, IEnumerable<IPropertySymbol> properties)
        {
            return component.Enumerate(AttributedWith, properties);
        }

        private static Component AttributedWith(IPropertySymbol property, Component component)
        {
            return component.AttributedWith(attribute => attribute
                .Named(property.Name)
                .OfType(property.Type));
        }
    }
}