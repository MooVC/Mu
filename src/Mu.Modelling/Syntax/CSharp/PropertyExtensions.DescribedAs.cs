namespace Mu.Modelling.Syntax.CSharp
{
    using System.ComponentModel;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.PropertyExtensions_Resources;

    /// <summary>
    /// Applies model metadata to C# property declarations.
    /// </summary>
    public static partial class PropertyExtensions
    {
        /// <summary>
        /// Adds a description attribute to the property when descriptive text is available.
        /// </summary>
        /// <param name="property">The property declaration to update.</param>
        /// <param name="description">The description from the model.</param>
        /// <returns>The updated property, or the original declaration for an empty description.</returns>
        public static Property DescribedAs(this Property property, Description description)
        {
            _ = property.MustNotBeNull(message: DescribedAsPropertyRequired);
            _ = description.MustNotBeNull(message: DescribedAsDescriptionRequired);

            return property.ForkOn(
                _ => description.IsUndescribed,
                @true: _ => _,
                @false: subject => subject.AttributedWith(
                    typeof(DescriptionAttribute),
                    attribute => attribute.WithArguments((Name: string.Empty, Value: $"\"{description}\""))));
        }
    }
}