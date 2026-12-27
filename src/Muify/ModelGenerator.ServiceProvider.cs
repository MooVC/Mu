namespace Muify
{
    using System;
    using System.Collections.Generic;
    using Light.GuardClauses;
    using Mu.Modelling;
    using Muify.Domain;
    using Muify.Hosting;
    using Muify.Serialization;
    using Muify.Service;
    using static Muify.ServiceProvider_Resources;
    using AreaComponent = Mu.Modelling.Model.Graph.Areas.Area.Components.Component;
    using Feature = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature;
    using FeatureReference = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature.Metadata.References.Poco;
    using Unit = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit;
    using UnitComponent = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Components.Component;
    using UnitIdentity = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Identity;

    /// <content>
    /// Registers the visitors used to generate source for each kind of model node.
    /// </content>
    public partial class ModelGenerator
    {
        /// <summary>
        /// Resolves the visitors that the model navigator requests for each node.
        /// </summary>
        internal sealed class ServiceProvider
            : IServiceProvider
        {
            private static readonly Type[] _componentVisitors = new Type[]
            {
                typeof(GenerateBinderWhenComponentVisited),
                typeof(GenerateEqualsOverrideWhenComponentVisited),
                typeof(GenerateGetHashCodeOverrideWhenComponentVisited),
                typeof(GenerateIdentifierComparabilityCompareToWhenComponentVisited),
                typeof(GenerateIdentifierComparabilityGreaterThanOperatorWhenComponentVisited),
                typeof(GenerateIdentifierComparabilityGreaterThanOrEqualOperatorWhenComponentVisited),
                typeof(GenerateIdentifierComparabilityLessThanOperatorWhenComponentVisited),
                typeof(GenerateIdentifierComparabilityLessThanOrEqualOperatorWhenComponentVisited),
                typeof(GenerateIdentifierComparabilityComparableInterfaceWhenComponentVisited),
                typeof(GenerateIdentifierEqualityEqualsOperatorWhenComponentVisited),
                typeof(GenerateIdentifierEqualityEqualsWhenComponentVisited),
                typeof(GenerateIdentifierEqualityNotEqualsOperatorWhenComponentVisited),
                typeof(GenerateIdentifierEqualityEquatableInterfaceWhenComponentVisited),
                typeof(GenerateIdentifierImplicitConversionWhenComponentVisited),
                typeof(GenerateSelfComparabilityCompareToWhenComponentVisited),
                typeof(GenerateSelfComparabilityGreaterThanOperatorWhenComponentVisited),
                typeof(GenerateSelfComparabilityGreaterThanOrEqualOperatorWhenComponentVisited),
                typeof(GenerateSelfComparabilityLessThanOperatorWhenComponentVisited),
                typeof(GenerateSelfComparabilityLessThanOrEqualOperatorWhenComponentVisited),
                typeof(GenerateSelfComparabilityComparableInterfaceWhenComponentVisited),
                typeof(GenerateSelfEqualityEqualsOperatorWhenComponentVisited),
                typeof(GenerateSelfEqualityEqualsWhenComponentVisited),
                typeof(GenerateSelfEqualityNotEqualsOperatorWhenComponentVisited),
                typeof(GenerateSelfEqualityEquatableInterfaceWhenComponentVisited),
            };

            private static readonly Type[] _featureReferenceVisitors = new Type[]
            {
                typeof(GenerateBinderWhenFeatureReferenceVisited),
            };

            private static readonly Type[] _featureVisitors = new Type[]
            {
                typeof(GenerateBaseWhenFeatureVisited),
                typeof(GenerateBinderWhenFeatureVisited),
                typeof(GenerateBuildExtensionWhenFeatureVisited),
                typeof(GenerateConfigurationWhenFeatureVisited),
                typeof(GenerateConstructorsWhenFeatureVisited),
                typeof(GenerateFactWhenFeatureVisited),
                typeof(GenerateGrpcClientWhenFeatureVisited),
                typeof(GenerateGrpcServiceContractWhenFeatureVisited),
                typeof(GenerateGrpcServiceWhenFeatureVisited),
                typeof(GenerateRegistrarWhenFeatureVisited),
                typeof(GenerateRegisterIpcClientWhenFeatureVisited),
                typeof(GenerateRegisterIpcHostWhenFeatureVisited),
                typeof(GenerateRegisterModeWhenFeatureVisited),
                typeof(GenerateServiceContractWhenFeatureVisited),
                typeof(GenerateServiceWhenFeatureVisited),
                typeof(GenerateTransformWhenFeatureVisited),
                typeof(GenerateWebApiClientWhenFeatureVisited),
                typeof(GenerateWebApiServiceWhenFeatureVisited),
            };

            private static readonly Type[] _metadataVisitors = new Type[]
            {
                typeof(GenerateBindersWhenSharedAssemblyVisited),
                typeof(GenerateBuildExtensionWhenHostVisited),
                typeof(GenerateProgramWhenApplicationVisited),
                typeof(GenerateBinderWhenSharedAssemblyVisited),
            };

            private static readonly Type[] _unitIdentityVisitors = new Type[]
            {
                typeof(GenerateRegistrarWhenUnitIdentityVisited),
            };

            private static readonly Type[] _unitVisitors = new Type[]
            {
                typeof(GenerateBaseWhenUnitVisited),
                typeof(GenerateBinderWhenUnitVisited),
                typeof(GenerateRegistrarWhenUnitVisited),
            };

            private static readonly IDictionary<Type, object> _services = new Dictionary<Type, object>
            {
                { typeof(IEnumerable<IModelVisitor<Model.Graph.Metadata, File>>), new[] { new CollectionVisitor<Model.Graph.Metadata>(_metadataVisitors) } },
                { typeof(IEnumerable<IModelVisitor<AreaComponent, File>>), new[] { new CollectionVisitor<AreaComponent>(_componentVisitors) } },
                { typeof(IEnumerable<IModelVisitor<Feature, File>>), new[] { new CollectionVisitor<Feature>(_featureVisitors) } },
                { typeof(IEnumerable<IModelVisitor<FeatureReference, File>>), new[] { new CollectionVisitor<FeatureReference>(_featureReferenceVisitors) } },
                { typeof(IEnumerable<IModelVisitor<Unit, File>>), new[] { new CollectionVisitor<Unit>(_unitVisitors) } },
                { typeof(IEnumerable<IModelVisitor<UnitComponent, File>>), new[] { new CollectionVisitor<UnitComponent>(_componentVisitors) } },
                { typeof(IEnumerable<IModelVisitor<UnitIdentity, File>>), new[] { new CollectionVisitor<UnitIdentity>(_unitIdentityVisitors) } },
            };

            /// <inheritdoc />
            public object GetService(Type serviceType)
            {
                _ = serviceType.MustNotBeNull(message: GetServiceServiceTypeRequired);

                if (_services.TryGetValue(serviceType, out object service))
                {
                    return service;
                }

                return default;
            }
        }
    }
}