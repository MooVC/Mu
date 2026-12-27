namespace Muify.Service.GenerateGrpcClientWhenFeatureVisitedTests;

using System.Collections.Generic;
using Mu.Modelling;
using Mu.Modelling.Testing;

public sealed partial class WhenObserveIsCalled
{
    [Test]
    public async Task GivenAFeatureWhenHasGrpcClientIsFalseThenClientIsGenerated()
    {
        // Arrange
        const string expectedHint = "MooVC.Testing.Mechanics.Car.Register.RegisterService.Grpc.Client";

        const string expected = """
            namespace MooVC.Testing.Mechanics.Car.Register;

            partial class RegisterService
            {
                public static partial class Grpc
                {
                    public sealed partial class Client(
                        IRegisterService.IGrpc client,
                        global::Mu.Communications.Tracing.IScribe scribe,
                        global::System.TimeSpan timeout)
                        : IRegisterService
                    {
                        private readonly IRegisterService.IGrpc _client = global::Light.GuardClauses.Check.MustNotBeNull(
                            client,
                            message: "The gRPC client must be provided.");

                        private readonly global::Mu.Communications.Tracing.IScribe _scribe = global::Light.GuardClauses.Check.MustNotBeNull(
                            scribe,
                            message: "The trace scribe must be provided.");

                        private readonly global::System.TimeSpan _timeout = global::Light.GuardClauses.Check.MustBePositive(
                            timeout,
                            message: "The gRPC timeout must be greater than zero.");

                        public async global::System.Threading.Tasks.Task<global::Mu.Result<global::MooVC.Testing.Mechanics.Car.Registration>> Register(
                            global::MooVC.Testing.Mechanics.Car.Register.Register register,
                            global::System.Threading.CancellationToken cancellationToken)
                        {
                            _ = global::Light.GuardClauses.Check.MustNotBeNull(register, message: "The request must be provided.");

                            using var scope = _scribe.Next(register, out global::Mu.Communications.Tracing.Ledger ledger);

                            var headers = new global::Grpc.Core.Metadata
                            {
                                { global::Mu.Communications.Tracing.CallContextExtensions.CausationHeader, ledger.Causation.ToString("D") },
                                { global::Mu.Communications.Tracing.CallContextExtensions.CorrelationHeader, ledger.Correlation.ToString("D") },
                            };

                            var callOptions = new global::Grpc.Core.CallOptions(
                                headers: headers,
                                deadline: global::System.DateTime.UtcNow.Add(_timeout),
                                cancellationToken: cancellationToken);

                            try
                            {
                                return await _client
                                    .Register(register, new global::ProtoBuf.Grpc.CallContext(callOptions))
                                    .ConfigureAwait(false);
                            }
                            catch (global::Grpc.Core.RpcException conflict) when (conflict.StatusCode == global::Grpc.Core.StatusCode.AlreadyExists
                                && conflict.Trailers.GetValue(global::Mu.Communications.Ipc.IdempotencyHeaders.Conflict) == register.Identity.ToString("D"))
                            {
                                throw new global::Mu.Persistence.IdempotencyConflictException(register.Identity);
                            }
                        }
                    }
                }
            }
            """;

        var visitor = new GenerateGrpcClientWhenFeatureVisited();
        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.HasGrpcClient(false));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo(expectedHint);
    }

    [Test]
    public async Task GivenAFeatureWhenHasGrpcClientThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateGrpcClientWhenFeatureVisited();
        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.HasGrpcClient(true));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAFeatureWhenOutOfScopeThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateGrpcClientWhenFeatureVisited();
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = TestData.Single.Register;

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}