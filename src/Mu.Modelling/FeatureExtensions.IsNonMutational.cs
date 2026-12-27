namespace Mu.Modelling
{
    using System;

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
            return feature.OfType(Feature.Kinds.NonMutational);
        }

        /// <summary>
        /// Configures the feature to query a view.
        /// </summary>
        /// <param name="feature">The feature to configure.</param>
        /// <param name="builder">Selects the source and view for the query.</param>
        /// <returns>The feature with the supplied query settings.</returns>
        public static Feature IsNonMutational(this Feature feature, Func<NonMutational, NonMutational> builder)
        {
            return feature
                .IsNonMutational()
                .WithNonMutational(builder);
        }
    }
}