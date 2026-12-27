namespace Mu.Modelling
{
    /// <content>Selects the read store for a query.</content>
    public static partial class MutationalExtensions
    {
        /// <summary>
        /// Selects the read store as the source for the view.
        /// </summary>
        /// <param name="nonMutational">The query to configure.</param>
        /// <returns>A query that reads from the read store.</returns>
        public static NonMutational FromReadStore(this NonMutational nonMutational)
        {
            return nonMutational.From(NonMutational.Kinds.ReadStore);
        }
    }
}