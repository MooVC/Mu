namespace Muify.Service.GenerateRegisterIpcClientWhenFeatureVisitedTests;

using Mu.Modelling;
using Mu.Modelling.Testing;

public sealed class WhenObserveIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAFeatureWhenOptionsAreMissingThenConfigurationAndRemoteTransportOverloadsAreGenerated(bool hasOtherRegistrations)
    {
        // Arrange
        const string expectedHint = "MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterIpcClient";

        const string expected = """
            #nullable enable

            namespace MooVC.Testing.Mechanics.Car.Register;

            public static partial class ContainerExtensions
            {
                extension(global::SimpleInjector.Container container)
                {
                    public global::SimpleInjector.Container RegisterIpcClient(global::Microsoft.Extensions.Configuration.IConfiguration configuration)
                    {
                        _ = global::Ardalis.GuardClauses.GuardClauseExtensions.Null(global::Ardalis.GuardClauses.Guard.Against, container, nameof(container), message: "The container must be provided.");
                        _ = global::Ardalis.GuardClauses.GuardClauseExtensions.Null(global::Ardalis.GuardClauses.Guard.Against, configuration, nameof(configuration), message: "The source for configuration values must be provided.");

                        var options = global::Microsoft.Extensions.Configuration.ConfigurationBinder.Get<global::MooVC.Testing.Mechanics.Car.Register.RegisterOptions>(
                            global::Mu.Configuration.IConfigurationExtensions.GetSection<global::MooVC.Testing.Mechanics.Car.Register.RegisterOptions>(configuration)) ?? new global::MooVC.Testing.Mechanics.Car.Register.RegisterOptions();

                        return global::MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterIpcClient(container, options.Remote);
                    }

                    public global::SimpleInjector.Container RegisterIpcClient(global::Mu.Configuration.Remote? options = default)
                    {
                        _ = global::Ardalis.GuardClauses.GuardClauseExtensions.Null(global::Ardalis.GuardClauses.Guard.Against, container, nameof(container), message: "The container must be provided.");
                        options ??= new global::Mu.Configuration.Remote();

                        if (options.Ipc == global::Mu.Configuration.IpcType.Grpc)
                        {
                            return global::Mu.Communications.Ipc.Grpc.Composition.ContainerExtensions.RegisterGrpcClient<global::MooVC.Testing.Mechanics.Car.Register.IRegisterService.IGrpc, global::MooVC.Testing.Mechanics.Car.Register.IRegisterService>(
                                container,
                                options.Grpc,
                                (client, scribe, timeout) => new global::MooVC.Testing.Mechanics.Car.Register.RegisterService.Grpc.Client(client, scribe, timeout));
                        }

                        if (options.Ipc == global::Mu.Configuration.IpcType.WebApi)
                        {
                            return global::Mu.Communications.Ipc.WebApi.Composition.ContainerExtensions.RegisterWebApiClient<global::MooVC.Testing.Mechanics.Car.Register.IRegisterService>(
                                container,
                                options.WebApi,
                                (client, scribe) => new global::MooVC.Testing.Mechanics.Car.Register.RegisterService.WebApi.Client(client, scribe));
                        }

                        throw new global::System.NotSupportedException("The configured IPC transport is not supported.");
                    }
                }
            }
            """;

        var visitor = new GenerateRegisterIpcClientWhenFeatureVisited();

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .HasBase(false)
            .HasIpcHostRegistration(hasOtherRegistrations)
            .HasModeRegistration(hasOtherRegistrations));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Hint).IsEqualTo(expectedHint);
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenExistingOptionsThenTheirExactQualificationIsUsedForConfigurationBinding()
    {
        // Arrange
        const string expectedHint = "MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterIpcClient";

        const string expected = """
            #nullable enable

            namespace MooVC.Testing.Mechanics.Car.Register;

            public static partial class ContainerExtensions
            {
                extension(global::SimpleInjector.Container container)
                {
                    public global::SimpleInjector.Container RegisterIpcClient(global::Microsoft.Extensions.Configuration.IConfiguration configuration)
                    {
                        _ = global::Ardalis.GuardClauses.GuardClauseExtensions.Null(global::Ardalis.GuardClauses.Guard.Against, container, nameof(container), message: "The container must be provided.");
                        _ = global::Ardalis.GuardClauses.GuardClauseExtensions.Null(global::Ardalis.GuardClauses.Guard.Against, configuration, nameof(configuration), message: "The source for configuration values must be provided.");

                        var options = global::Microsoft.Extensions.Configuration.ConfigurationBinder.Get<global::MooVC.Testing.Configuration.CustomOptions>(
                            global::Mu.Configuration.IConfigurationExtensions.GetSection<global::MooVC.Testing.Configuration.CustomOptions>(configuration)) ?? new global::MooVC.Testing.Configuration.CustomOptions();

                        return global::MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterIpcClient(container, options.Remote);
                    }

                    public global::SimpleInjector.Container RegisterIpcClient(global::Mu.Configuration.Remote? options = default)
                    {
                        _ = global::Ardalis.GuardClauses.GuardClauseExtensions.Null(global::Ardalis.GuardClauses.Guard.Against, container, nameof(container), message: "The container must be provided.");
                        options ??= new global::Mu.Configuration.Remote();

                        if (options.Ipc == global::Mu.Configuration.IpcType.Grpc)
                        {
                            return global::Mu.Communications.Ipc.Grpc.Composition.ContainerExtensions.RegisterGrpcClient<global::MooVC.Testing.Mechanics.Car.Register.IRegisterService.IGrpc, global::MooVC.Testing.Mechanics.Car.Register.IRegisterService>(
                                container,
                                options.Grpc,
                                (client, scribe, timeout) => new global::MooVC.Testing.Mechanics.Car.Register.RegisterService.Grpc.Client(client, scribe, timeout));
                        }

                        if (options.Ipc == global::Mu.Configuration.IpcType.WebApi)
                        {
                            return global::Mu.Communications.Ipc.WebApi.Composition.ContainerExtensions.RegisterWebApiClient<global::MooVC.Testing.Mechanics.Car.Register.IRegisterService>(
                                container,
                                options.WebApi,
                                (client, scribe) => new global::MooVC.Testing.Mechanics.Car.Register.RegisterService.WebApi.Client(client, scribe));
                        }

                        throw new global::System.NotSupportedException("The configured IPC transport is not supported.");
                    }
                }
            }
            """;

        var visitor = new GenerateRegisterIpcClientWhenFeatureVisited();

        Poco options = Poco.Undefined
            .HasBase(true)
            .HasOptionsBase(true)
            .WithCharacteristics(characteristics => characteristics.IsClass(true).IsRecord(true))
            .WithQualification((Name: "CustomOptions", Qualifier: "MooVC.Testing.Configuration"));

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.WithOptions(options));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Hint).IsEqualTo(expectedHint);
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenAFeatureWhenClientRegistrationExistsThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegisterIpcClientWhenFeatureVisited();
        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.HasIpcClientRegistration(true));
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
        var visitor = new GenerateRegisterIpcClientWhenFeatureVisited();
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = TestData.Single.Register;

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}