namespace Muify.ModelGeneratorTests;

using System.IO;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.Configuration;
using Mu.Composition;
using Mu.Serialization;
using ProtoBuf.Meta;
using SimpleInjector;
using SimpleInjector.Lifestyles;

public sealed partial class WhenInitializeIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenSeveralHostsUsingTheSameFeatureThenItsBinderRunsOnceEvenAfterSerialization(bool customBinder)
    {
        // Arrange
        const int expectedBindings = 1;
        const int generatedField = 4;
        const int customField = 17;
        const int hostCount = 3;
        const string featureName = "Open";
        string unit = customBinder ? "AccountCustomBindings" : "AccountGeneratedBindings";
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        string featureNamespace = $"{qualifier}.{featureName}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit, countBindings: true), qualifier);

        string source = CreateHostingFeatureSource(qualifier, featureName);

        if (customBinder)
        {
            source += $$"""

                namespace {{featureNamespace}}
                {
                    using Mu.Serialization;
                    using ProtoBuf.Meta;

                    public sealed partial record Open : IBinder
                    {
                        public static int Bindings { get; private set; }

                        static RuntimeTypeModel IBinder.Bind(RuntimeTypeModel model)
                        {
                            Bindings++;
                            var metadata = model.Add(typeof(Open), false);
                            metadata.UseConstructor = false;
                            metadata.Add(1, nameof(Identity));
                            metadata.Add(2, nameof(Proposed));
                            metadata.Add({{customField}}, nameof(Name));

                            return model;
                        }
                    }
                }
                """;
        }

        HostingProject feature = await CompileHostingProject(source, featureNamespace, OutputKind.DynamicallyLinkedLibrary, "Definitions.cs", domain.Reference);
        Type aggregate = domain.Assembly.GetType($"{qualifier}.{unit}", throwOnError: true)!;
        Type request = feature.Assembly.GetType($"{featureNamespace}.{featureName}", throwOnError: true)!;
        object original = Activator.CreateInstance(request)!;
        PropertyInfo name = request.GetProperty("Name")!;
        name.SetValue(original, HostingPayload);
        using var buffer = new MemoryStream();

        // Act
        await Task.WhenAll(Enumerable.Range(0, hostCount).Select(_ => Task.Run(async () =>
        {
            await using WebApplication host = InvokeHostingBuild(feature, featureNamespace, featureName, CreateHostingBuilder(featureName));
        })));

        RuntimeTypeModel.Default.Serialize(buffer, original);
        buffer.Position = 0;
        await using WebApplication restarted = InvokeHostingBuild(feature, featureNamespace, featureName, CreateHostingBuilder(featureName));
        object restored = RuntimeTypeModel.Default.Deserialize(buffer, value: null, type: request);

        // Assert
        _ = await Assert.That(aggregate.GetProperty("Bindings")!.GetValue(default)).IsEqualTo(expectedBindings);
        _ = await Assert.That(name.GetValue(restored)).IsEqualTo(HostingPayload);
        ValueMember field = RuntimeTypeModel.Default[request].GetFields().Single(member => member.Name == name.Name);
        _ = await Assert.That(field.FieldNumber).IsEqualTo(customBinder ? customField : generatedField);

        if (customBinder)
        {
            _ = await Assert.That(request.GetProperty("Bindings")!.GetValue(default)).IsEqualTo(expectedBindings);
        }
    }

    [Test]
    [Arguments("class")]
    [Arguments("record")]
    public async Task GivenAUnitWithGeneratedAndCustomBindersThenItsRegistrarAppliesTheBinders(string kind)
    {
        // Arrange
        string source = $$"""
            namespace MooVC.Testing.Mechanics.Car;

            public sealed partial record Car : Mu.Modelling.State.Aggregate
            {
                public Details Details { get; init; } = new(string.Empty);

                public Owner Owner { get; init; } = new(string.Empty);
            }

            public sealed partial record Details(string Value);

            public sealed {{kind}} Owner : Mu.Serialization.IBinder
            {
                public Owner(string name)
                {
                    Name = name;
                }

                public string Name { get; }

                public static ProtoBuf.Meta.RuntimeTypeModel Bind(ProtoBuf.Meta.RuntimeTypeModel model)
                {
                    var metadata = model.Add(typeof(Owner), false);
                    metadata.UseConstructor = false;
                    metadata.Add(1, nameof(Name));

                    return model;
                }
            }
            """;

        Assembly assembly = await CompileRegistrar(source, AssemblyName);
        Type registrar = assembly.GetType($"{AssemblyName}.Car", throwOnError: true)!;
        Type details = assembly.GetType($"{AssemblyName}.Details", throwOnError: true)!;
        Type owner = assembly.GetType($"{AssemblyName}.Owner", throwOnError: true)!;

        // Act
        ApplyRegistrar(registrar);

        // Assert
        _ = await Assert.That(RuntimeTypeModel.Default.IsDefined(registrar)).IsTrue();
        _ = await Assert.That(RuntimeTypeModel.Default.IsDefined(details)).IsTrue();
        _ = await Assert.That(RuntimeTypeModel.Default.IsDefined(owner)).IsTrue();
        _ = await Assert.That(RuntimeTypeModel.Default[owner].GetFields()).HasSingleItem();
    }

    [Test]
    public async Task GivenAFeatureWithNestedPayloadBindersThenItsRegistrarAppliesTheBinders()
    {
        // Arrange
        const string featureAssemblyName = "MooVC.Testing.Mechanics.Car.Search";

        const string source = """
            namespace MooVC.Testing.Mechanics.Car
            {
                public sealed record Car : Mu.Modelling.State.Aggregate;
            }

            namespace MooVC.Testing.Mechanics.Car.Search
            {
                public sealed partial record Search : global::Mu.Modelling.Behavior.Query<global::MooVC.Testing.Mechanics.Car.Car>
                {
                    public Search()
                    {
                    }

                    public Details Details { get; init; } = new(string.Empty);

                    public Extras.Details Extra { get; init; } = new(string.Empty);

                    public sealed record Result(string Value);
                }

                public sealed partial record Details(string Value);
            }

            namespace MooVC.Testing.Mechanics.Car.Search.Extras
            {
                public sealed partial record Details(string Value);
            }
            """;

        Assembly assembly = await CompileRegistrar(source, featureAssemblyName);
        Type registrar = assembly.GetType($"{featureAssemblyName}.Search", throwOnError: true)!;
        Type details = assembly.GetType($"{featureAssemblyName}.Details", throwOnError: true)!;
        Type extra = assembly.GetType($"{featureAssemblyName}.Extras.Details", throwOnError: true)!;

        // Act
        ApplyRegistrar(registrar);

        // Assert
        _ = await Assert.That(RuntimeTypeModel.Default.IsDefined(registrar)).IsTrue();
        _ = await Assert.That(RuntimeTypeModel.Default.IsDefined(details)).IsTrue();
        _ = await Assert.That(RuntimeTypeModel.Default.IsDefined(extra)).IsTrue();
        _ = await Assert.That(RuntimeTypeModel.Default[details].GetFields()).HasSingleItem();
        _ = await Assert.That(RuntimeTypeModel.Default[extra].GetFields()).HasSingleItem();
    }

    private static void ApplyRegistrar(Type registrar)
    {
        using var container = new Container();
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        _ = RuntimeTypeModel.Default.AddMu();
        IConfiguration configuration = new ConfigurationBuilder().Build();
        MethodInfo method = registrar.GetMethod(nameof(IRegistrar.Register))!;

        _ = method.Invoke(default, [configuration, container]);
    }

    private static async Task<Assembly> CompileRegistrar(string source, string assemblyName)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source)],
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ModelGenerator());
        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out _);
        using var stream = new MemoryStream();
        EmitResult emitted = generated.Emit(stream);

        _ = await Assert.That(emitted.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)).IsEmpty();

        return Assembly.Load(stream.ToArray());
    }
}