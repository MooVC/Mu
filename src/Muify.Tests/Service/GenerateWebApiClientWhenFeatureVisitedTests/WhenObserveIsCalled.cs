namespace Muify.Service.GenerateWebApiClientWhenFeatureVisitedTests;

using System.Collections.Generic;
using Mu.Modelling;
using Mu.Modelling.Testing;

public sealed class WhenObserveIsCalled
{
    [Test]
    [Arguments("", "MooVC.Testing.Mechanics.Car", "/Testing/Mechanics/Car/Register", 1, "Register", "register", "global::MooVC.Testing.Mechanics.Car.Registration")]
    [Arguments("Extra.One", "MooVC.Testing.Extra.One.Mechanics.Car", "/Testing/Extra/One/Mechanics/Car/Register", 1, "Register", "register", "global::MooVC.Testing.Extra.One.Mechanics.Car.Registration")]
    [Arguments("", "MooVC.Testing.Mechanics.Car", "/Testing/Mechanics/Car/FindCarsBy", 0, "FindCarsBy", "findCarsBy", "global::MooVC.Testing.Mechanics.Car.FindCarsBy.FindCarsBy.Result")]
    [Arguments("", "MooVC.Testing.Mechanics.Car", "/Testing/Mechanics/Car/Unregister", 2, "Unregister", "unregister", "global::Mu.Modelling.State.Revision")]
    public async Task GivenAFeatureWhenHasWebApiClientIsFalseThenClientIsGenerated(
        string scope,
        string domainNamespace,
        string route,
        int featureIndex,
        string featureName,
        string requestName,
        string resultType)
    {
        // Arrange
        string expectedHint = $"{domainNamespace}.{featureName}.{featureName}Service.WebApi.Client";

        string expected = $$"""
            namespace {{domainNamespace}}.{{featureName}};

            partial class {{featureName}}Service
            {
                public static partial class WebApi
                {
                    public sealed partial class Client(global::System.Net.Http.HttpClient client, global::Mu.Communications.Tracing.IScribe scribe)
                        : I{{featureName}}Service
                    {
                        private readonly global::System.Net.Http.HttpClient _client = global::Light.GuardClauses.Check.MustNotBeNull(
                            client,
                            message: "The HTTP client must be provided.");

                        private readonly global::Mu.Communications.Tracing.IScribe _scribe = global::Light.GuardClauses.Check.MustNotBeNull(
                            scribe,
                            message: "The trace scribe must be provided.");

                        public async global::System.Threading.Tasks.Task<global::Mu.Result<{{resultType}}>> {{featureName}}(
                            global::{{domainNamespace}}.{{featureName}}.{{featureName}} {{requestName}},
                            global::System.Threading.CancellationToken cancellationToken)
                        {
                            _ = global::Light.GuardClauses.Check.MustNotBeNull({{requestName}}, message: "The request must be provided.");

                            return await global::Mu.Communications.Ipc.WebApi.HttpClientExtensions
                                .ExecuteWebApi<global::{{domainNamespace}}.{{featureName}}.{{featureName}}, {{resultType}}>(
                                    _client,
                                    "{{route}}",
                                    {{requestName}},
                                    _scribe,
                                    cancellationToken)
                                .ConfigureAwait(false);
                        }
                    }
                }
            }
            """;

        var visitor = new GenerateWebApiClientWhenFeatureVisited();
        Feature definitionFeature = TestData.Single.Features._Value[featureIndex].WithMetadata(metadata => metadata.HasWebApiClient(false));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = GetFeature(definitionFeature, scope, featureIndex);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo(expectedHint);
    }

    [Test]
    public async Task GivenAFeatureWhenHasWebApiClientThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateWebApiClientWhenFeatureVisited();
        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.HasWebApiClient(true));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = GetFeature(register, string.Empty);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAFeatureWhenOutOfScopeThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateWebApiClientWhenFeatureVisited();
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = TestData.Single.Register;

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    private static Model.Graph.Areas.Area.Units.Unit.Features.Feature GetFeature(Feature feature, string scope, int featureIndex = 1)
    {
        Model model = TestData.Single.Model.ScopedWithin(scope);
        Model.Graph.Areas areas = new(model, model.Areas);
        Model.Graph.Areas.Area area = new(areas, 0, model, model.Areas[0]);
        Model.Graph.Areas.Area.Units units = new(area, model, area._Value.Units);
        Model.Graph.Areas.Area.Units.Unit unit = new(units, 0, model, units._Value[0]);
        Model.Graph.Areas.Area.Units.Unit.Features features = new(unit, model, unit._Value.Features);

        return new(features, featureIndex, model, feature);
    }
}