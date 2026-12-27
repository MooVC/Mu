namespace Mu.Modelling
{
    using System.Diagnostics.CodeAnalysis;
    using Fluentify;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <content>Describes how a component orders values.</content>
    public partial class Component
    {
        /// <content>Tracks the ordering members found for an operand type.</content>
        internal partial class Semantics
        {
            /// <summary>
            /// Records the comparison interface, method and operators available for an operand type.
            /// </summary>
            [Fluentify]
            [Valuify]
            internal sealed partial class Comparability
            {
                /// <summary>
                /// Represents a case where ordering does not apply to the selected operand.
                /// </summary>
                [SuppressMessage("Critical Code Smell", "S3218:Inner class members should not shadow outer class \"static\" or type members", Justification = "API Standard")]
                public static readonly Comparability OutOfScope = new Comparability();

                /// <summary>
                /// Gets or sets a value indicating whether a matching CompareTo method exists.
                /// </summary>
                /// <value>A flag that defaults to <see langword="false"/>.</value>
                public bool HasCompareTo { get; set; }

                /// <summary>
                /// Gets or sets a value indicating whether the greater-than operator exists.
                /// </summary>
                /// <value>A flag that defaults to <see langword="false"/>.</value>
                public bool HasGreaterThanOperator { get; set; }

                /// <summary>
                /// Gets or sets a value indicating whether the greater-than-or-equal operator exists.
                /// </summary>
                /// <value>A flag that defaults to <see langword="false"/>.</value>
                public bool HasGreaterThanOrEqualOperator { get; set; }

                /// <summary>
                /// Gets or sets a value indicating whether the less-than operator exists.
                /// </summary>
                /// <value>A flag that defaults to <see langword="false"/>.</value>
                public bool HasLessThanOperator { get; set; }

                /// <summary>
                /// Gets or sets a value indicating whether the less-than-or-equal operator exists.
                /// </summary>
                /// <value>A flag that defaults to <see langword="false"/>.</value>
                public bool HasLessThanOrEqualOperator { get; set; }

                /// <summary>
                /// Gets or sets the status of the comparison interface for this operand.
                /// </summary>
                /// <value>The presence of the comparison interface, or the not-applicable status for unordered operands.</value>
                [Descriptor("IsComparable")]
                public Presence IsComparable { get; set; } = Presence.NotApplicable;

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