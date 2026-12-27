namespace Mu.Modelling
{
    using Light.GuardClauses;
    using static Mu.Modelling.MutationalExtensions_Resources;

    /// <content>Configures transitions on existing aggregates.</content>
    public static partial class MutationalExtensions
    {
        /// <summary>
        /// Specifies that the change applies to an existing aggregate.
        /// </summary>
        /// <param name="mutational">The mutation to configure.</param>
        /// <returns>A transitional mutation.</returns>
        public static Mutational IsTransitional(this Mutational mutational)
        {
            return mutational.MustNotBeNull(message: IsTransitionalMutationalRequired).OfType(Mutational.Kinds.Transitional);
        }
    }
}