namespace Mu.Modelling
{
    using Monify;

    /// <content>Distinguishes operations by their effect on aggregate state.</content>
    public partial class Feature
    {
        /// <summary>
        /// Classifies a feature as a mutation or a query.
        /// </summary>
        [Monify(Type = typeof(string))]
        public sealed partial class Kinds
        {
            /// <summary>
            /// A feature that changes aggregate state.
            /// </summary>
            public static readonly Kinds Mutational = "Mutational";

            /// <summary>
            /// A feature that reads data without changing aggregate state.
            /// </summary>
            public static readonly Kinds NonMutational = "NonMutational";

            private Kinds(string value)
            {
                _value = value;
            }

            /// <summary>
            /// Gets a value indicating whether the feature changes aggregate state.
            /// </summary>
            /// <value><see langword="true"/> when this value equals <see cref="Mutational"/>.</value>
            public bool IsMutational => this == Mutational;

            /// <summary>
            /// Gets a value indicating whether the feature only reads data.
            /// </summary>
            /// <value><see langword="true"/> when this value equals <see cref="NonMutational"/>.</value>
            public bool IsNonMutational => this == NonMutational;

            /// <inheritdoc />
            public override string ToString()
            {
                return _value;
            }
        }
    }
}