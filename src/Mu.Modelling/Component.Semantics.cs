namespace Mu.Modelling
{
    using Fluentify;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <content>Describes the declarations and operations found on a component.</content>
    public partial class Component
    {
        /// <summary>
        /// Records component members that the source generator can reuse.
        /// </summary>
        [Fluentify]
        [Valuify]
        internal sealed partial class Semantics
        {
            /// <summary>
            /// Represents a case where the component is outside the current compilation's generation scope.
            /// </summary>
            public static readonly Semantics OutOfScope = new Semantics();

            /// <summary>
            /// Gets or sets the declaration form and modifiers of the component.
            /// </summary>
            /// <value>The type declaration flags, initially unset.</value>
            public Characteristics Characteristics { get; set; } = Characteristics.Undefined;

            /// <summary>
            /// Gets or sets a value indicating whether the component already supplies a serialization binder.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasBinder { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the component overrides object equality.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasEqualsOverride { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the component overrides the hash code calculation.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasGetHashCodeOverride { get; set; } = true;

            /// <summary>
            /// Gets or sets the operations between the component and its identifier.
            /// </summary>
            /// <value>The comparison, equality and conversion capabilities for the identifier type.</value>
            public Capabilities Identifier { get; set; } = new Capabilities();

            /// <summary>
            /// Gets a value indicating whether this metadata matches <see cref="OutOfScope"/>.
            /// </summary>
            /// <value><see langword="true"/> when the generator can skip this metadata.</value>
            [Ignore]
            public bool IsOutOfScope => this == OutOfScope;

            /// <summary>
            /// Gets or sets the operations between two instances of the component.
            /// </summary>
            /// <value>The comparison, equality and conversion capabilities for the component type.</value>
            public Capabilities Self { get; set; } = Capabilities.OutOfScope;
        }
    }
}