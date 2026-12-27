namespace Mu.Modelling
{
    using Fluentify;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes the C# declaration forms and modifiers a generated partial declaration must match.
    /// </summary>
    [Fluentify]
    [Valuify]
    internal sealed partial class Characteristics
    {
        /// <summary>
        /// Represents an unspecified type description.
        /// </summary>
        public static readonly Characteristics Undefined = new Characteristics();

        /// <summary>
        /// Gets or sets a value indicating whether the type is a class.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsClass { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the type is an interface.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsInterface { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the declaration is a record.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsRecord { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the declaration uses the readonly modifier.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsReadOnly { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the declaration is a ref struct.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsRef { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the type is a struct.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsStruct { get; set; }

        /// <summary>
        /// Gets a value indicating whether this type description matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        public bool IsUndefined => this == Undefined;
    }
}