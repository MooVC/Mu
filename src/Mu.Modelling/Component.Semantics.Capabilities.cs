namespace Mu.Modelling
{
    using System.Diagnostics.CodeAnalysis;
    using Fluentify;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <content>Groups operations by their operand type.</content>
    public partial class Component
    {
        /// <content>Tracks the operations available for one operand type.</content>
        internal partial class Semantics
        {
            /// <summary>
            /// Describes the operations supported between a component and a given operand type.
            /// </summary>
            [Fluentify]
            [Valuify]
            internal sealed partial class Capabilities
            {
                /// <summary>
                /// Represents a case where the operand requires no generated operations.
                /// </summary>
                [SuppressMessage("Critical Code Smell", "S3218:Inner class members should not shadow outer class \"static\" or type members", Justification = "API Standard")]
                public static readonly Capabilities OutOfScope = new Capabilities();

                /// <summary>
                /// Gets or sets the ordering operations available for this operand.
                /// </summary>
                /// <value>The comparison capabilities or the out-of-scope marker when ordering does not apply.</value>
                public Comparability Comparability { get; set; } = Comparability.OutOfScope;

                /// <summary>
                /// Gets or sets the equality operations available for this operand.
                /// </summary>
                /// <value>The equality capabilities or the out-of-scope marker when equality was not analysed.</value>
                public Equality Equality { get; set; } = Equality.OutOfScope;

                /// <summary>
                /// Gets or sets a value indicating whether an implicit conversion exists for this operand.
                /// </summary>
                /// <value>A flag that defaults to <see langword="true"/>.</value>
                public bool HasImplicitConversion { get; set; } = true;

                /// <summary>
                /// Gets a value indicating whether this metadata matches <see cref="OutOfScope"/>.
                /// </summary>
                /// <value><see langword="true"/> when the generator can skip this metadata.</value>
                [Ignore]
                public bool IsOutOfScope => this == OutOfScope;
            }
        }
    }
}