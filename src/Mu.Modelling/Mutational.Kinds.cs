namespace Mu.Modelling
{
    using Monify;

    /// <content>Classifies changes to an aggregate.</content>
    public partial class Mutational
    {
        /// <summary>
        /// Identifies whether a mutation creates or updates an aggregate.
        /// </summary>
        [Monify(Type = typeof(string))]
        public sealed partial class Kinds
        {
            /// <summary>
            /// A change that creates an aggregate.
            /// </summary>
            public static readonly Kinds Creational = "Creational";

            /// <summary>
            /// A change to an existing aggregate.
            /// </summary>
            public static readonly Kinds Transitional = "Transitional";

            private Kinds(string value)
            {
                _value = value;
            }

            /// <summary>
            /// Gets a value indicating whether the mutation creates an aggregate.
            /// </summary>
            /// <value><see langword="true"/> when this value equals <see cref="Creational"/>.</value>
            public bool IsCreational => this == Creational;

            /// <summary>
            /// Gets a value indicating whether the mutation changes an existing aggregate.
            /// </summary>
            /// <value><see langword="true"/> when this value equals <see cref="Transitional"/>.</value>
            public bool IsTransitional => this == Transitional;

            /// <inheritdoc />
            public override string ToString()
            {
                return _value;
            }
        }
    }
}