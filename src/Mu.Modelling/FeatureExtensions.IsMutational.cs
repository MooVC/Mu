namespace Mu.Modelling
{
    using System;
    using Light.GuardClauses;
    using static Mu.Modelling.FeatureExtensions_Resources;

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
            _ = feature.MustNotBeNull(message: IsMutationalFeatureRequired);
            _ = builder.MustNotBeNull(message: IsMutationalBuilderRequired);

            return feature
                .OfType(Feature.Kinds.Mutational)
                .WithMutational(builder);
        }
    }
}