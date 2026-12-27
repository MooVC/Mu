namespace Muify.Semantics
{
    using System.Collections.Immutable;
    using System.Linq;
    using System.Threading;
    using Microsoft.CodeAnalysis;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Service;
    using static Muify.Semantics.INamedTypeSymbolExtensions;

    /// <summary>
    /// Builds the model that drives source generation from a Roslyn compilation.
    /// </summary>
    internal static partial class CompilationExtensions
    {
        /// <summary>
        /// Infers the project model using the assembly name as the application namespace.
        /// </summary>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="cancellationToken">The token used to cancel model discovery.</param>
        /// <returns>The model for the inferred project role.</returns>
        internal static Model ParseModel(this Compilation compilation, CancellationToken cancellationToken)
        {
            return compilation.ParseModel(string.Empty, cancellationToken);
        }

        /// <summary>
        /// Classifies the project and collects the metadata needed to generate its source.
        /// </summary>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="rootNamespace">The project root namespace, or an empty string to use the assembly name.</param>
        /// <param name="cancellationToken">The token used to cancel model discovery.</param>
        /// <returns>The model for a host, unit, feature or shared assembly.</returns>
        internal static Model ParseModel(this Compilation compilation, string rootNamespace, CancellationToken cancellationToken)
        {
            string assemblyName = compilation.AssemblyName ?? string.Empty;
            string applicationNamespace = string.IsNullOrWhiteSpace(rootNamespace) ? assemblyName : rootNamespace;

            var assemblies = compilation.ReferencedAssemblyNames
                .Select(reference => reference.Name)
                .ToImmutableArray();

            string hostNamespace = HasHostSuffix(applicationNamespace) ? applicationNamespace : assemblyName;

            if (HasHostSuffix(hostNamespace))
            {
                string[] hostSegments = hostNamespace.Split('.');
                string buildName = $"Build{hostSegments[hostSegments.Length - 2]}";

                Model host = Model.Undefined
                    .For(hostSegments[0])
                    .Named(hostSegments[1])
                    .ScopedWithin(GetModelScope(hostSegments, hostSegments.Length - 3));

                return compilation.WithApplicationMetadata(host, assemblies, hostNamespace, buildName, true, compilation.GetHostedFeatures());
            }

            INamedTypeSymbol definition = compilation.GetProjectDefinition(applicationNamespace);
            ProjectKind kind = definition.GetProjectKind();

            if (kind == ProjectKind.Undefined && applicationNamespace != assemblyName)
            {
                definition = compilation.GetProjectDefinition(assemblyName);
                kind = definition.GetProjectKind();
            }

            string projectNamespace = definition?.ContainingNamespace.ToDisplayString() ?? applicationNamespace;
            string[] segments = projectNamespace.Split('.');

            const int MinimumUnitSegments = 4;
            const int MinimumFeatureSegments = 5;

            bool isFeature = kind == ProjectKind.Feature && segments.Length >= MinimumFeatureSegments;
            bool isUnit = kind == ProjectKind.Unit && segments.Length >= MinimumUnitSegments;

            if (!isFeature && !isUnit)
            {
                return compilation.WithApplicationMetadata(
                    Model.Undefined,
                    assemblies,
                    applicationNamespace,
                    string.Empty,
                    false,
                    ImmutableArray<Qualification>.Empty,
                    isSharedProject: kind == ProjectKind.Undefined);
            }

            Name company = segments[0];
            Name name = segments[1];
            int areaIndex = segments.Length - (isFeature ? 3 : 2);
            int unitIndex = areaIndex + 1;
            Feature feature = Feature.Undefined;

            if (isFeature)
            {
                feature = compilation.ParseFeatureModel((Area: segments[areaIndex], Feature: definition.Name, Unit: segments[unitIndex]), definition);
            }

            string domainNamespace = isFeature
                ? projectNamespace.Substring(0, projectNamespace.LastIndexOf('.'))
                : projectNamespace;

            Model model = compilation
                .ParseDomainModel(feature, (Area: segments[areaIndex], Unit: segments[unitIndex]), cancellationToken, domainNamespace);

            if (model.IsUndefined)
            {
                return compilation.WithApplicationMetadata(Model.Undefined, assemblies, projectNamespace, string.Empty, false, ImmutableArray<Qualification>.Empty);
            }

            model = model.For(company)
                .Named(name)
                .ScopedWithin(GetModelScope(segments, areaIndex));

            ImmutableArray<Qualification> features = feature.IsUndefined
                ? ImmutableArray<Qualification>.Empty
                : ImmutableArray.Create(definition.ToQualification());

            bool canBuild = HasCustomFeatureBuildMethod(feature) || CanGenerateFeatureBuildMethod(feature);
            string featureBuildName = !feature.IsUndefined && canBuild ? $"Build{feature.Name}" : string.Empty;

            return compilation.WithApplicationMetadata(model, assemblies, projectNamespace, featureBuildName, false, features);
        }

        private static bool CanGenerateFeatureBuildMethod(Feature feature)
        {
            return (feature.Metadata.IsPartial || feature.Metadata.HasRegistrar)
                && GenerateRegisterModeWhenFeatureVisited.CanGenerate(feature);
        }

        private static Qualifier GetModelScope(string[] segments, int areaIndex)
        {
            return new Qualifier(segments.Skip(2).Take(areaIndex - 2).Select(segment => (Name)segment).ToImmutableArray());
        }

        private static bool HasCustomFeatureBuildMethod(Feature feature)
        {
            return feature.Metadata.HasBuildExtension || feature.Metadata.HasBuilderBuildExtension;
        }
    }
}