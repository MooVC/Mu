namespace Mu.Modelling.Syntax.CSharp
{
    using System.ComponentModel;
    using Ardalis.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.FieldExtensions_Resources;

    /// <summary>
    /// Applies model metadata to C# field declarations.
    /// </summary>
    public static partial class FieldExtensions
    {
        /// <summary>
        /// Adds a description attribute to the field when descriptive text is available.
        /// </summary>
        /// <param name="field">The field declaration to update.</param>
        /// <param name="description">The description from the model.</param>
        /// <returns>The updated field, or the original declaration for an empty description.</returns>
        public static Field DescribedAs(this Field field, Description description)
        {
            _ = Guard.Against.Null(field, message: DescribedAsFieldRequired);
            _ = Guard.Against.Null(description, message: DescribedAsDescriptionRequired);

            return field.ForkOn(
                _ => description.IsUndescribed,
                @true: _ => _,
                @false: subject => subject.AttributedWith(
                    typeof(DescriptionAttribute),
                    attribute => attribute.WithArguments((Name: string.Empty, Value: $"\"{description}\""))));
        }
    }
}