namespace Muify.Service.GenerateWebApiServiceWhenFeatureVisitedTests;

using System.Collections.Generic;
using Mu.Modelling;
using Mu.Modelling.Testing;

public sealed class WhenObserveIsCalled
{
    [Test]
    [Arguments("", "MooVC.Testing.Mechanics.Car", 1, "Register", "register", "global::MooVC.Testing.Mechanics.Car.Registration")]
    [Arguments("Extra.One", "MooVC.Testing.Extra.One.Mechanics.Car", 1, "Register", "register", "global::MooVC.Testing.Extra.One.Mechanics.Car.Registration")]
    [Arguments("", "MooVC.Testing.Mechanics.Car", 0, "FindCarsBy", "findCarsBy", "global::MooVC.Testing.Mechanics.Car.FindCarsBy.FindCarsBy.Result")]
    [Arguments("", "MooVC.Testing.Mechanics.Car", 2, "Unregister", "unregister", "global::Mu.Modelling.State.Revision")]
    public async Task GivenAFeatureWhenHasWebApiServiceIsFalseThenServiceIsGenerated(
        string scope,
        string domainNamespace,
        int featureIndex,
        string featureName,
        string requestName,
        string resultType)
    {
        // Arrange
        string expectedHint = $"{domainNamespace}.{featureName}.{featureName}Service.WebApi.Service";

        string ledgerCall = featureIndex == 1
            ? "ToLedger(context, register);"
            : $$"""
                ToLedger(
                                    context,
                                    {{requestName}});
                """;

        string expected = $$"""
            namespace {{domainNamespace}}.{{featureName}};

            using Ardalis.GuardClauses;

            partial class {{featureName}}Service
            {
                public static partial class WebApi
                {
                    public sealed partial class Service(
                        global::Mu.Communications.Mediation.IMediator mediator,
                        global::Mu.Auditing.IScopeManager manager,
                        global::Mu.Communications.Tracing.IScribe scribe)
                    {
                        public async global::System.Threading.Tasks.Task<global::Mu.Result<{{resultType}}>> {{featureName}}(
                            global::{{domainNamespace}}.{{featureName}}.{{featureName}} {{requestName}},
                            global::Microsoft.AspNetCore.Http.HttpContext context)
                        {
                            _ = global::Ardalis.GuardClauses.Guard.Against.Null({{requestName}}, message: "The request must be provided.");
                            _ = global::Ardalis.GuardClauses.Guard.Against.Null(context, message: "The HTTP context must be provided.");

                            global::Mu.Communications.Tracing.Ledger ledger = global::Mu.Communications.Ipc.WebApi.HttpContextExtensions.{{ledgerCall}}

                            using (manager.Begin(global::Mu.Auditing.Scope.External))
                            {
                                using (scribe.Set(ledger))
                                {
                                    return await mediator
                                        .Execute<global::{{domainNamespace}}.{{featureName}}.{{featureName}}, {{resultType}}>(
                                            {{requestName}},
                                            context.RequestAborted)
                                        .ConfigureAwait(false);
                                }
                            }
                        }
                    }
                }
            }
            """;

        var visitor = new GenerateWebApiServiceWhenFeatureVisited();
        Feature definitionFeature = TestData.Single.Features._Value[featureIndex].WithMetadata(metadata => metadata.HasWebApiService(false));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = GetFeature(definitionFeature, scope, featureIndex);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo(expectedHint);
    }

    [Test]
    public async Task GivenAFeatureWhenHasWebApiServiceThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateWebApiServiceWhenFeatureVisited();
        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.HasWebApiService(true));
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
        var visitor = new GenerateWebApiServiceWhenFeatureVisited();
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