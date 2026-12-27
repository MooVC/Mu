namespace Mu.Modelling
{
    using System;
    using Light.GuardClauses;
    using static Mu.Modelling.FeatureExtensions_Resources;

    /// <content>Configures features that read data without changing aggregate state.</content>
    public static partial class FeatureExtensions
    {
        /// <summary>
        /// Marks the feature as a query.
        /// </summary>
        /// <param name="feature">The feature to configure.</param>
        /// <returns>The feature with its kind set to non-mutational.</returns>
        public static Feature IsNonMutational(this Feature feature)
        {
            return feature.MustNotBeNull(message: IsNonMutationalFeatureRequired).OfType(Feature.Kinds.NonMutational);
        }

        /// <summary>
        /// Configures the feature to query a view.
        /// </summary>
        /// <param name="feature">The feature to configure.</param>
        /// <param name="builder">Selects the source and view for the query.</param>
        /// <returns>The feature with the supplied query settings.</returns>
        public static Feature IsNonMutational(this Feature feature, Func<NonMutational, NonMutational> builder)
        {
            _ = feature.MustNotBeNull(message: IsNonMutationalFeatureRequired);
            _ = builder.MustNotBeNull(message: IsNonMutationalBuilderRequired);

            return feature
                .OfType(Feature.Kinds.NonMutational)
                .WithNonMutational(builder);
        }
    }
}