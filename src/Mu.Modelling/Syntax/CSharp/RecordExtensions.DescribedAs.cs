namespace Mu.Modelling.Syntax.CSharp
{
    using System.ComponentModel;
    using Ardalis.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.RecordExtensions_Resources;

    /// <summary>
    /// Applies model metadata to C# record declarations.
    /// </summary>
    public static partial class RecordExtensions
    {
        /// <summary>
        /// Adds a description attribute to the record when descriptive text is available.
        /// </summary>
        /// <param name="record">The record declaration to update.</param>
        /// <param name="description">The description from the model.</param>
        /// <returns>The updated record, or the original declaration for an empty description.</returns>
        public static Record DescribedAs(this Record record, Description description)
        {
            _ = Guard.Against.Null(record, message: DescribedAsRecordRequired);
            _ = Guard.Against.Null(description, message: DescribedAsDescriptionRequired);

            return record.ForkOn(
                _ => description.IsUndescribed,
                @true: _ => _,
                @false: subject => subject.AttributedWith(
                    typeof(DescriptionAttribute),
                    attribute => attribute.WithArguments((Name: string.Empty, Value: $"\"{description}\""))));
        }
    }
}