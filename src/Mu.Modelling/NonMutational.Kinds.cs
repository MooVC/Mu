namespace Mu.Modelling
{
    using Monify;

    /// <content>Identifies the data source for a query.</content>
    public partial class NonMutational
    {
        /// <summary>
        /// Selects the store from which a query obtains its data.
        /// </summary>
        [Monify(Type = typeof(string))]
        public sealed partial class Kinds
        {
            /// <summary>
            /// A query served by the read store.
            /// </summary>
            public static readonly Kinds ReadStore = "ReadStore";

            /// <summary>
            /// A query served by the write store.
            /// </summary>
            public static readonly Kinds WriteStore = "WriteStore";

            private Kinds(string value)
            {
                _value = value;
            }

            /// <summary>
            /// Gets a value indicating whether the query reads from the read store.
            /// </summary>
            /// <value><see langword="true"/> when this value equals <see cref="ReadStore"/>.</value>
            public bool IsReadStore => this == ReadStore;

            /// <summary>
            /// Gets a value indicating whether the query reads from the write store.
            /// </summary>
            /// <value><see langword="true"/> when this value equals <see cref="WriteStore"/>.</value>
            public bool IsWriteStore => this == WriteStore;

            /// <inheritdoc />
            public override string ToString()
            {
                return _value;
            }
        }
    }
}