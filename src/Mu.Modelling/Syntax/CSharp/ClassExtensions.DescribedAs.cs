namespace Mu.Modelling.Syntax.CSharp
{
    using System.ComponentModel;
    using Ardalis.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.ClassExtensions_Resources;

    /// <summary>
    /// Applies model metadata to C# class declarations.
    /// </summary>
    public static partial class ClassExtensions
    {
        /// <summary>
        /// Adds a description attribute to the class when descriptive text is available.
        /// </summary>
        /// <param name="class">The class declaration to update.</param>
        /// <param name="description">The description from the model.</param>
        /// <returns>The updated class, or the original declaration for an empty description.</returns>
        public static Class DescribedAs(this Class @class, Description description)
        {
            _ = Guard.Against.Null(@class, message: DescribedAsClassRequired);
            _ = Guard.Against.Null(description, message: DescribedAsDescriptionRequired);

            return @class.ForkOn(
                _ => description.IsUndescribed,
                @true: _ => _,
                @false: subject => subject.AttributedWith(
                    typeof(DescriptionAttribute),
                    attribute => attribute.WithArguments((Name: string.Empty, Value: $"\"{description}\""))));
        }
    }
}