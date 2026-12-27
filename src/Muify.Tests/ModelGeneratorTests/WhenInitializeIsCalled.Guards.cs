namespace Muify.ModelGeneratorTests;

using System.Net.Http;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Mu;
using Mu.Auditing;
using Mu.Communications.Mediation;
using Mu.Communications.Tracing;
using Mu.Configuration;
using Muify.Service;
using Muify.Syntax.CSharp;
using ProtoBuf.Grpc;
using SimpleInjector;

public sealed partial class WhenInitializeIsCalled
{
    private const string GuardUnitName = "VehicleRegistrationGuards";

    private static readonly Lazy<Task<Assembly>> _guardAssembly = new(() => CompileRegistrar(
        CreateModeFeatureSource(GuardUnitName),
        GetModeFeatureNamespace(GuardUnitName)));

    public static IEnumerable<(string Name, string Dependency, string Message)> GuardServiceDependencies()
    {
        yield return ("OpenService", "mediator", GenerateServiceWhenFeatureVisited_Resources.ObserveMediatorRequired);
        yield return ("OpenService", "manager", GenerateServiceWhenFeatureVisited_Resources.ObserveManagerRequired);
        yield return ("OpenService", "scribe", GenerateServiceWhenFeatureVisited_Resources.ObserveScribeRequired);
        yield return ("OpenService+Grpc+Service", "mediator", GenerateGrpcServiceWhenFeatureVisited_Resources.ObserveMediatorRequired);
        yield return ("OpenService+Grpc+Service", "manager", GenerateGrpcServiceWhenFeatureVisited_Resources.ObserveManagerRequired);
        yield return ("OpenService+Grpc+Service", "scribe", GenerateGrpcServiceWhenFeatureVisited_Resources.ObserveScribeRequired);
        yield return ("OpenService+WebApi+Service", "mediator", GenerateWebApiServiceWhenFeatureVisited_Resources.ObserveMediatorRequired);
        yield return ("OpenService+WebApi+Service", "manager", GenerateWebApiServiceWhenFeatureVisited_Resources.ObserveManagerRequired);
        yield return ("OpenService+WebApi+Service", "scribe", GenerateWebApiServiceWhenFeatureVisited_Resources.ObserveScribeRequired);
        yield return ("OpenService+Grpc+Client", "client", GenerateGrpcClientWhenFeatureVisited_Resources.ObserveClientRequired);
        yield return ("OpenService+Grpc+Client", "scribe", GenerateGrpcClientWhenFeatureVisited_Resources.ObserveScribeRequired);
        yield return ("OpenService+WebApi+Client", "client", GenerateWebApiClientWhenFeatureVisited_Resources.ObserveClientRequired);
        yield return ("OpenService+WebApi+Client", "scribe", GenerateWebApiClientWhenFeatureVisited_Resources.ObserveScribeRequired);
    }

    [Test]
    [Arguments("RegisterMode", typeof(Options), false)]
    [Arguments("RegisterMode", typeof(Options), true)]
    [Arguments("RegisterIpcHost", typeof(Hosted), false)]
    [Arguments("RegisterIpcHost", typeof(Hosted), true)]
    [Arguments("RegisterIpcClient", typeof(Remote), false)]
    [Arguments("RegisterIpcClient", typeof(Remote), true)]
    public async Task GivenANullContainerThenItsGuardIdentifiesTheContainer(string methodName, Type optionsType, bool usesConfiguration)
    {
        // Arrange
        const string expectedMessage = "The container must be provided.";
        const string expectedParameter = "container";
        Assembly assembly = await _guardAssembly.Value;
        Type argumentType = usesConfiguration ? typeof(IConfiguration) : optionsType;
        object argument = usesConfiguration ? new ConfigurationBuilder().Build() : Activator.CreateInstance(optionsType)!;
        MethodInfo registration = GetGuardRegistration(assembly, methodName, argumentType);

        // Act
        Exception? failure = CaptureModeFailure(() => _ = registration.Invoke(default, [default, argument]));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        var exception = (ArgumentNullException)failure!;
        _ = await Assert.That(exception.ParamName).IsEqualTo(expectedParameter);
        _ = await Assert.That(exception.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    [Arguments("RegisterMode")]
    [Arguments("RegisterIpcHost")]
    [Arguments("RegisterIpcClient")]
    public async Task GivenANullConfigurationThenItsGuardIdentifiesTheConfigurationSource(string methodName)
    {
        // Arrange
        const string expectedMessage = "The source for configuration values must be provided.";
        const string expectedParameter = "configuration";
        Assembly assembly = await _guardAssembly.Value;
        MethodInfo registration = GetGuardRegistration(assembly, methodName, typeof(IConfiguration));
        using var container = new Container();

        // Act
        Exception? failure = CaptureModeFailure(() => _ = registration.Invoke(default, [container, default]));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        var exception = (ArgumentNullException)failure!;
        _ = await Assert.That(exception.ParamName).IsEqualTo(expectedParameter);
        _ = await Assert.That(exception.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    [Arguments("RegisterMode", typeof(Options))]
    [Arguments("RegisterIpcHost", typeof(Hosted))]
    [Arguments("RegisterIpcClient", typeof(Remote))]
    public async Task GivenNullOptionalOptionsThenRegistrationUsesDefaultsAndReturnsTheContainer(string methodName, Type optionsType)
    {
        // Arrange
        Assembly assembly = await _guardAssembly.Value;
        MethodInfo registration = GetGuardRegistration(assembly, methodName, optionsType);
        Type aggregate = assembly.GetType($"{ModeAreaNamespace}.{GuardUnitName}.{GuardUnitName}", throwOnError: true)!;
        using Container container = CreateModeContainer(aggregate);

        // Act
        object? result = registration.Invoke(default, [container, default]);

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(container);
    }

    [Test]
    [MethodDataSource(nameof(GuardServiceDependencies))]
    public async Task GivenAMissingServiceDependencyThenConstructionFailsBeforeTheFirstCall(string name, string dependency, string expectedMessage)
    {
        // Arrange
        Assembly assembly = await _guardAssembly.Value;
        Type service = assembly.GetType($"{GetModeFeatureNamespace(GuardUnitName)}.{name}", throwOnError: true)!;
        ConstructorInfo constructor = service.GetConstructors().Single();

        using var client = new HttpClient();
        object?[] arguments = CreateServiceDependencies(assembly, name, client);
        int missing = Array.FindIndex(constructor.GetParameters(), parameter => parameter.Name == dependency);
        arguments[missing] = default;

        // Act
        Exception? failure = CaptureModeFailure(() => _ = constructor.Invoke(arguments));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(dependency);
        _ = await Assert.That(failure.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    [Arguments(-1)]
    [Arguments(0)]
    public async Task GivenANonPositiveGrpcTimeoutThenTheGeneratedClientRejectsTheDeadline(int seconds)
    {
        // Arrange
        const string parameter = "timeout";
        string expectedMessage = GenerateGrpcClientWhenFeatureVisited_Resources.ObserveTimeoutPositive;
        Assembly assembly = await _guardAssembly.Value;
        string grpc = $"{GetModeFeatureNamespace(GuardUnitName)}.OpenService+Grpc";
        Type service = assembly.GetType($"{grpc}+Service", throwOnError: true)!;
        Type client = assembly.GetType($"{grpc}+Client", throwOnError: true)!;
        IScribe scribe = Substitute.For<IScribe>();
        object endpoint = Activator.CreateInstance(service, Substitute.For<IMediator>(), Substitute.For<IScopeManager>(), scribe)!;
        TimeSpan timeout = TimeSpan.FromSeconds(seconds);

        // Act
        Exception? failure = CaptureModeFailure(() => _ = Activator.CreateInstance(client, endpoint, scribe, timeout));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentOutOfRangeException>();
        _ = await Assert.That(((ArgumentOutOfRangeException)failure!).ParamName).IsEqualTo(parameter);
        _ = await Assert.That(failure.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    [Arguments("Open", "Bind", "model")]
    [Arguments("Opened", "op_Implicit", "subject")]
    public async Task GivenANullInputThenTheGeneratedMethodIdentifiesTheArgument(string typeName, string methodName, string parameter)
    {
        // Arrange
        Assembly assembly = await _guardAssembly.Value;
        Type type = assembly.GetType($"{GetModeFeatureNamespace(GuardUnitName)}.{typeName}", throwOnError: true)!;
        MethodInfo method = type.GetMethod(methodName)!;
        object?[] arguments = new object?[method.GetParameters().Length];

        string expectedMessage = methodName == "Bind"
            ? RecordExtensions_Resources.WithBinderModelRequired
            : GenerateFactWhenFeatureVisited_Resources.ObserveSubjectRequired;

        // Act
        Exception? failure = CaptureModeFailure(() => _ = method.Invoke(default, arguments));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(parameter);
        _ = await Assert.That(failure.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    [Arguments("OpenService", "open")]
    [Arguments("OpenService+Grpc+Client", "open")]
    [Arguments("OpenService+Grpc+Service", "open")]
    [Arguments("OpenService+WebApi+Client", "open")]
    [Arguments("OpenService+WebApi+Service", "open")]
    [Arguments("OpenService+WebApi+Service", "context")]
    public async Task GivenAMissingServiceArgumentThenTheGeneratedOperationIdentifiesTheArgument(string name, string missing)
    {
        // Arrange
        Assembly assembly = await _guardAssembly.Value;
        string feature = GetModeFeatureNamespace(GuardUnitName);
        Type service = assembly.GetType($"{feature}.{name}", throwOnError: true)!;
        Type request = assembly.GetType($"{feature}.Open", throwOnError: true)!;
        using var client = new HttpClient();
        object subject = Activator.CreateInstance(service, CreateServiceDependencies(assembly, name, client))!;
        MethodInfo method = service.GetMethod("Open")!;
        object? open = missing == nameof(open) ? default : Activator.CreateInstance(request);

        object? context = name switch
        {
            "OpenService+Grpc+Service" => default(CallContext),
            "OpenService+WebApi+Service" => missing == nameof(context) ? default : new DefaultHttpContext(),
            _ => CancellationToken.None,
        };

        // Act
        object pending = method.Invoke(subject, [open, context])!;
        Task operation = pending is Task task ? task : ((ValueTask<Result<Guid>>)pending).AsTask();
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => operation);

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("aggregate")]
    [Arguments("fact")]
    public async Task GivenAMissingTransformArgumentThenApplyIdentifiesTheArgument(string missing)
    {
        // Arrange
        Assembly assembly = await _guardAssembly.Value;
        string feature = GetModeFeatureNamespace(GuardUnitName);
        Type transform = assembly.GetType($"{feature}.Transform", throwOnError: true)!;
        object subject = Activator.CreateInstance(transform)!;
        MethodInfo apply = transform.GetMethod("Apply")!;
        Type aggregateType = assembly.GetType($"{ModeAreaNamespace}.{GuardUnitName}.{GuardUnitName}", throwOnError: true)!;
        Type factType = assembly.GetType($"{feature}.Opened", throwOnError: true)!;
        object? aggregate = missing == nameof(aggregate) ? default : Activator.CreateInstance(aggregateType);
        object? fact = missing == nameof(fact) ? default : Activator.CreateInstance(factType, nonPublic: true);

        string expectedMessage = missing == nameof(fact)
            ? GenerateTransformWhenFeatureVisited_Resources.ObserveFactRequired
            : GenerateTransformWhenFeatureVisited_Resources.ObserveAggregateRequired;

        // Act
        Exception? failure = CaptureModeFailure(() => _ = apply.Invoke(subject, [aggregate, fact]));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(missing);
        _ = await Assert.That(failure.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    private static object?[] CreateServiceDependencies(Assembly assembly, string name, HttpClient client)
    {
        IScribe scribe = Substitute.For<IScribe>();

        if (name == "OpenService+WebApi+Client")
        {
            return [client, scribe];
        }

        IMediator mediator = Substitute.For<IMediator>();
        IScopeManager manager = Substitute.For<IScopeManager>();

        if (name == "OpenService+Grpc+Client")
        {
            Type service = assembly.GetType($"{GetModeFeatureNamespace(GuardUnitName)}.OpenService+Grpc+Service", throwOnError: true)!;
            object endpoint = Activator.CreateInstance(service, mediator, manager, scribe)!;

            return [endpoint, scribe, TimeSpan.FromSeconds(1)];
        }

        return [mediator, manager, scribe];
    }

    private static MethodInfo GetGuardRegistration(Assembly assembly, string methodName, Type optionsType)
    {
        string featureNamespace = GetModeFeatureNamespace(GuardUnitName);
        Type extensions = assembly.GetType($"{featureNamespace}.ContainerExtensions", throwOnError: true)!;

        return extensions.GetMethod(methodName, [typeof(Container), optionsType])!;
    }
}