namespace Muify.ModelGeneratorTests;

using System.Reflection;
using Microsoft.Extensions.Configuration;
using Mu.Composition;
using Mu.Serialization;
using Muify.Syntax.CSharp;
using SimpleInjector;

public sealed partial class WhenInitializeIsCalled
{
    private const string GuardDomainName = "CarGuardChecks";

    private const string GuardDomainNamespace = $"{HostingAreaNamespace}.{GuardDomainName}";

    private const string GuardSharedNamespace = "MooVC.Testing.Shared.GuardContracts";

    private static readonly Lazy<Task<HostingProject>> _guardDomain = new(() => CompileHostingProject(
        CreateGuardDomainSource(),
        GuardDomainNamespace));

    private static readonly Lazy<Task<Assembly>> _guardShared = new(() => CompileRegistrar(
        $$"""
        namespace {{GuardSharedNamespace}};

        public readonly partial record struct Size(int Width);

        public sealed partial class Details
        {
            public string Value { get; init; }
        }

        public sealed partial record Color(string Name);
        """,
        GuardSharedNamespace));

    [Test]
    [Arguments(GuardDomainName, "configuration")]
    [Arguments(GuardDomainName, "container")]
    [Arguments("Allocator", "configuration")]
    [Arguments("Allocator", "container")]
    [Arguments("Open", "configuration")]
    [Arguments("Open", "container")]
    public async Task GivenAMissingRegistrarArgumentThenTheGeneratedRegistrarIdentifiesTheArgument(string typeName, string missing)
    {
        // Arrange
        bool isFeature = typeName == "Open";
        Assembly assembly = isFeature ? await _guardAssembly.Value : (await _guardDomain.Value).Assembly;
        string qualifier = isFeature ? GetModeFeatureNamespace(GuardUnitName) : GuardDomainNamespace;
        Type type = assembly.GetType($"{qualifier}.{typeName}", throwOnError: true)!;
        MethodInfo register = type.GetMethod(nameof(IRegistrar.Register))!;
        IConfiguration? configuration = missing == nameof(configuration) ? default : new ConfigurationBuilder().Build();
        using Container? container = missing == nameof(container) ? default : new Container();

        string expectedMessage = (typeName, missing) switch
        {
            ("Allocator", nameof(configuration)) => ClassExtensions_Resources.WithRegistrarConfigurationRequired,
            ("Allocator", _) => ClassExtensions_Resources.WithRegistrarContainerRequired,
            (_, nameof(configuration)) => RecordExtensions_Resources.WithRegistrarConfigurationRequired,
            _ => RecordExtensions_Resources.WithRegistrarContainerRequired,
        };

        // Act
        Exception? failure = CaptureModeFailure(() => _ = register.Invoke(default, [configuration, container]));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(missing);
        _ = await Assert.That(failure.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    [Arguments(GuardDomainName, false)]
    [Arguments("Wheel", false)]
    [Arguments("Size", true)]
    [Arguments("Details", true)]
    [Arguments("Color", true)]
    [Arguments("Binder", true)]
    public async Task GivenANullModelThenTheGeneratedBinderIdentifiesTheArgument(string typeName, bool shared)
    {
        // Arrange
        const string parameter = "model";
        Assembly assembly = shared ? await _guardShared.Value : (await _guardDomain.Value).Assembly;
        string qualifier = shared ? GuardSharedNamespace : GuardDomainNamespace;
        Type type = assembly.GetType($"{qualifier}.{typeName}", throwOnError: true)!;
        MethodInfo bind = type.GetMethod(nameof(IBinder.Bind))!;

        string expectedMessage = typeName switch
        {
            "Size" => StructExtensions_Resources.WithBinderModelRequired,
            GuardDomainName or "Color" => RecordExtensions_Resources.WithBinderModelRequired,
            _ => ClassExtensions_Resources.WithBinderModelRequired,
        };

        // Act
        Exception? failure = CaptureModeFailure(() => _ = bind.Invoke(default, [default]));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(parameter);
        _ = await Assert.That(failure.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    public async Task GivenANullEntityThenTheGeneratedIdentifierConversionIdentifiesTheSubject()
    {
        // Arrange
        const string parameter = "subject";
        HostingProject domain = await _guardDomain.Value;
        Type wheel = domain.Assembly.GetType($"{GuardDomainNamespace}.Wheel", throwOnError: true)!;
        MethodInfo convert = wheel.GetMethod("op_Implicit")!;

        // Act
        Exception? failure = CaptureModeFailure(() => _ = convert.Invoke(default, [default]));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(parameter);
    }

    [Test]
    [Arguments("op_Equality", false, false)]
    [Arguments("op_Inequality", false, true)]
    [Arguments("op_GreaterThan", false, false)]
    [Arguments("op_GreaterThanOrEqual", false, false)]
    [Arguments("op_LessThan", false, false)]
    [Arguments("op_LessThanOrEqual", false, false)]
    [Arguments("op_Equality", true, false)]
    [Arguments("op_Inequality", true, true)]
    [Arguments("op_GreaterThan", true, false)]
    [Arguments("op_GreaterThanOrEqual", true, false)]
    [Arguments("op_LessThan", true, false)]
    [Arguments("op_LessThanOrEqual", true, false)]
    public async Task GivenANullLeftEntityThenTheGeneratedOperatorHandlesItWithoutDereferencingIt(string operation, bool compareIdentifier, bool expected)
    {
        // Arrange
        const int identifier = 1;
        HostingProject domain = await _guardDomain.Value;
        Type wheel = domain.Assembly.GetType($"{GuardDomainNamespace}.Wheel", throwOnError: true)!;
        Type operand = compareIdentifier ? typeof(int) : wheel;
        MethodInfo comparison = wheel.GetMethod(operation, [wheel, operand])!;
        object right = compareIdentifier ? identifier : Activator.CreateInstance(wheel)!;

        // Act
        bool result = (bool)comparison.Invoke(default, [default, right])!;

        // Assert
        _ = await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments("op_Equality", false)]
    [Arguments("op_Inequality", true)]
    [Arguments("op_GreaterThan", true)]
    [Arguments("op_GreaterThanOrEqual", true)]
    [Arguments("op_LessThan", false)]
    [Arguments("op_LessThanOrEqual", false)]
    public async Task GivenANullRightEntityThenTheGeneratedOperatorOrdersItBeforeTheLeftEntity(string operation, bool expected)
    {
        // Arrange
        HostingProject domain = await _guardDomain.Value;
        Type wheel = domain.Assembly.GetType($"{GuardDomainNamespace}.Wheel", throwOnError: true)!;
        MethodInfo comparison = wheel.GetMethod(operation, [wheel, wheel])!;
        object left = Activator.CreateInstance(wheel)!;

        // Act
        bool result = (bool)comparison.Invoke(default, [left, default])!;

        // Assert
        _ = await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenANullObjectThenTheGeneratedEntityReportsInequality()
    {
        // Arrange
        HostingProject domain = await _guardDomain.Value;
        Type wheel = domain.Assembly.GetType($"{GuardDomainNamespace}.Wheel", throwOnError: true)!;
        object entity = Activator.CreateInstance(wheel)!;

        // Act
        bool result = entity.Equals(default);

        // Assert
        _ = await Assert.That(result).IsFalse();
    }

    private static string CreateGuardDomainSource()
    {
        return CreateHostingDomainSource(GuardDomainName) + $$"""

            namespace Muify.Domain
            {
                public sealed class IdentityAttribute : System.Attribute;
            }

            namespace {{GuardDomainNamespace}}
            {
                using System;
                using System.Threading;
                using System.Threading.Tasks;
                using Mu.Modelling.Behavior;
                using Mu.Modelling.Services;

                public sealed partial record {{GuardDomainName}}
                {
                    public Wheel Wheel { get; init; } = new();
                }

                public sealed partial class Wheel
                {
                    [Muify.Domain.Identity]
                    public int Location { get; set; }
                }

                public sealed partial class Allocator : IAllocator<Guid>
                {
                    public ValueTask<Guid> Allocate<TUseCase>(TUseCase useCase, CancellationToken cancellationToken)
                        where TUseCase : UseCase
                        => ValueTask.FromResult(Guid.NewGuid());

                    public ValueTask Confirm(Guid identity, CancellationToken cancellationToken)
                        => ValueTask.CompletedTask;

                    public ValueTask Surrender(Guid identity, CancellationToken cancellationToken)
                        => ValueTask.CompletedTask;
                }
            }
            """;
    }
}