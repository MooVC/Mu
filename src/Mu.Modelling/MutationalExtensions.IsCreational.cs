namespace Mu.Modelling
{
    /// <summary>
    /// Selects the kind of mutation or the source of a query.
    /// </summary>
    public static partial class MutationalExtensions
    {
        /// <summary>
        /// Specifies that the change creates an aggregate.
        /// </summary>
        /// <param name="mutational">The mutation to configure.</param>
        /// <returns>A creational mutation.</returns>
        public static Mutational IsCreational(this Mutational mutational)
        {
            return mutational.OfType(Mutational.Kinds.Creational);
        }
    }
}