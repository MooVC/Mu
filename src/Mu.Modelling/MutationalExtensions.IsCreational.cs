namespace Mu.Modelling
{
    using Light.GuardClauses;
    using static Mu.Modelling.MutationalExtensions_Resources;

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
            return mutational.MustNotBeNull(message: IsCreationalMutationalRequired).OfType(Mutational.Kinds.Creational);
        }
    }
}