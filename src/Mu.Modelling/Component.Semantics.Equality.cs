namespace Mu.Modelling
{
    using System.Diagnostics.CodeAnalysis;
    using Fluentify;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <content>Describes how a component tests values for equality.</content>
    public partial class Component
    {
        /// <content>Tracks the equality members found for an operand type.</content>
        internal partial class Semantics
        {
            /// <summary>
            /// Records the equality interface, method and operators available for an operand type.
            /// </summary>
            [Fluentify]
            [Valuify]
            internal sealed partial class Equality
            {
                /// <summary>
                /// Represents a case where the operand requires no generated equality members.
                /// </summary>
                [SuppressMessage("Critical Code Smell", "S3218:Inner class members should not shadow outer class \"static\" or type members", Justification = "API Standard")]
                public static readonly Equality OutOfScope = new Equality();

                /// <summary>
                /// Gets or sets a value indicating whether a public Equals method accepts this operand type.
                /// </summary>
                /// <value>A flag that defaults to <see langword="true"/>.</value>
                public bool HasEquatable { get; set; } = true;

                /// <summary>
                /// Gets or sets a value indicating whether the equality operator exists.
                /// </summary>
                /// <value>A flag that defaults to <see langword="true"/>.</value>
                public bool HasEqualsOperator { get; set; } = true;

                /// <summary>
                /// Gets or sets a value indicating whether the inequality operator exists.
                /// </summary>
                /// <value>A flag that defaults to <see langword="true"/>.</value>
                public bool HasNotEqualsOperator { get; set; } = true;

                /// <summary>
                /// Gets or sets a value indicating whether the component implements the typed equality interface for this operand.
                /// </summary>
                /// <value>A flag that defaults to <see langword="true"/>.</value>
                public bool IsEquatable { get; set; } = true;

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