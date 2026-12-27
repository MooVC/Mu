namespace Mu.Modelling
{
    /// <content>Selects the write store for a query.</content>
    public static partial class MutationalExtensions
    {
        /// <summary>
        /// Selects the write store as the source for the view.
        /// </summary>
        /// <param name="nonMutational">The query to configure.</param>
        /// <returns>A query that reads from the write store.</returns>
        public static NonMutational FromWriteStore(this NonMutational nonMutational)
        {
            return nonMutational.From(NonMutational.Kinds.WriteStore);
        }
    }
}