namespace Mu.Modelling
{
    using System;

    /// <summary>
    /// Configures how a feature reads or changes aggregate state.
    /// </summary>
    public static partial class FeatureExtensions
    {
        /// <summary>
        /// Configures the feature to change aggregate state.
        /// </summary>
        /// <param name="feature">The feature to configure.</param>
        /// <param name="builder">Configures the change and the fact it raises.</param>
        /// <returns>The feature with the supplied mutation settings.</returns>
        public static Feature IsMutational(this Feature feature, Func<Mutational, Mutational> builder)
        {
            return feature
                .OfType(Feature.Kinds.Mutational)
                .WithMutational(builder);
        }
    }
}