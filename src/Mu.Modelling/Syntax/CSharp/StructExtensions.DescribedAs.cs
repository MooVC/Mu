namespace Mu.Modelling.Components.Syntax.CSharp
{
    using System.ComponentModel;
    using Ardalis.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.StructExtensions_Resources;

    /// <summary>
    /// Applies model metadata to C# struct declarations.
    /// </summary>
    public static partial class StructExtensions
    {
        /// <summary>
        /// Adds a description attribute to the struct when descriptive text is available.
        /// </summary>
        /// <param name="struct">The struct declaration to update.</param>
        /// <param name="description">The description from the model.</param>
        /// <returns>The updated struct, or the original declaration for an empty description.</returns>
        public static Struct DescribedAs(this Struct @struct, Description description)
        {
            _ = Guard.Against.Null(@struct, message: DescribedAsStructRequired);
            _ = Guard.Against.Null(description, message: DescribedAsDescriptionRequired);

            return @struct.ForkOn(
                _ => description.IsUndescribed,
                @true: _ => _,
                @false: @class => @class.AttributedWith(
                    typeof(DescriptionAttribute),
                    attribute => attribute.WithArguments((Name: string.Empty, Value: $"\"{description}\""))));
        }
    }
}