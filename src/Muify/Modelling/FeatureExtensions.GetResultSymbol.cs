namespace Muify.Modelling
{
    using Light.GuardClauses;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Modelling.FeatureExtensions_Resources;
    using Feature = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature;

    /// <summary>
    /// Determines the result types used by generated feature services.
    /// </summary>
    internal static partial class FeatureExtensions
    {
        /// <summary>
        /// Resolves the result type for a feature.
        /// </summary>
        /// <param name="feature">The feature whose service contract is being generated.</param>
        /// <returns>The nested result record for a query or explicit result, otherwise the new identity for creation or the revision for a transition.</returns>
        public static Symbol GetResultSymbol(this Feature feature)
        {
            _ = feature.MustNotBeNull(message: GetResultSymbolFeatureRequired);

            if (feature._Value.Results.Length > 0 || !feature._Value.Type.IsMutational)
            {
                return (Name: $"{feature._Value.Name}.Result", Qualifier: feature.Namespace);
            }

            return feature._Value.Mutational.Type.IsCreational
                ? feature.Features.Unit._Value.Identity.GetSymbol(feature.Features.Unit.Namespace)
                : (Symbol)(Name: "Revision", Qualifier: "Mu.Modelling.State");
        }
    }
}