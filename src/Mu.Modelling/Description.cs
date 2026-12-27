namespace Mu.Modelling
{
    using Ardalis.GuardClauses;
    using Fluentify;
    using Monify;
    using MooVC.Syntax;
    using MooVC.Syntax.Validation;

    /// <summary>
    /// Holds descriptive text for a model element or generated declaration.
    /// </summary>
    [AutoInitializeWith(nameof(Undescribed))]
    [Monify(Type = typeof(string))]
    public sealed partial class Description
    {
        /// <summary>
        /// Represents the absence of a description.
        /// </summary>
        public static readonly Description Undescribed = new Description(string.Empty);

        /// <summary>
        /// Initializes a new instance of the <see cref="Description"/> class.
        /// </summary>
        /// <param name="value">The description text. A null value becomes an empty string.</param>
        public Description(string value)
        {
            _value = value ?? string.Empty;
        }

        /// <summary>
        /// Gets a value indicating whether the description is empty.
        /// </summary>
        /// <value><see langword="true"/> when the text equals the empty string.</value>
        public bool IsUndescribed => this == Undescribed;

        /// <summary>
        /// Converts the description to a source snippet.
        /// </summary>
        /// <param name="description">The description to convert.</param>
        /// <returns>A snippet containing the description text.</returns>
        public static implicit operator Snippet(Description description)
        {
            Guard.Against.Conversion<Description, Snippet>(description);

            return description._value;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return _value;
        }
    }
}