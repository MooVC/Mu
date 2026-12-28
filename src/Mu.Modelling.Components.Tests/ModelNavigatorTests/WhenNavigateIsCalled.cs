namespace Mu.Modelling.Components.ModelNavigatorTests;

using System.Reflection;
using System.Runtime.Loader;
using Light.GuardClauses.Exceptions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.DependencyInjection;
using MooVC.Modelling;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Testing;
using File = MooVC.Modelling.File;
using Type = System.Type;

public sealed class WhenNavigateIsCalled
{
    private static readonly Lazy<Task<Type>> _consumer = new(CompileConsumer);

    [Test]
    [Arguments("Allocate", "useCase", typeof(ArgumentNullException), "The use case must be provided.")]
    [Arguments("Confirm", "identity", typeof(ArgumentDefaultException), "The identity to confirm must not be the default value.")]
    [Arguments("Surrender", "identity", typeof(ArgumentDefaultException), "The identity to surrender must not be the default value.")]
    [Arguments("CreateValue", "Make", typeof(ArgumentNullException), "The Make argument must be provided.")]
    [Arguments("CreateResult", "Make", typeof(ArgumentNullException), "The Make argument must be provided.")]
    public async Task GivenInvalidInputThenTheGeneratedCodeIdentifiesTheArgument(string method, string parameter, Type expected, string message)
    {
        // Arrange
        Type consumer = await _consumer.Value;
        Action invoke = consumer.GetMethod(method)!.CreateDelegate<Action>();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(invoke);

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(parameter);
        _ = await Assert.That(error.Message).Contains(message);
    }

    [Test]
    public async Task GivenNullableInputsAndDefaultValuesThenPositionalRecordsPreserveTheirValues()
    {
        // Arrange
        Type consumer = await _consumer.Value;
        Func<bool> roundTrip = consumer.GetMethod("RoundTrip")!.CreateDelegate<Func<bool>>();

        // Act
        bool preserved = roundTrip();

        // Assert
        _ = await Assert.That(preserved).IsTrue();
    }

    private static async Task<Type> CompileConsumer()
    {
        const string consumer = """
            global using System;
            using Acme.Travel.Road;
            using Acme.Travel.Road.Car.Find;
            using MooVC.Testing.Mechanics.Car;
            using Mu.Modelling.Behavior;

            public static class Consumer
            {
                public static void Allocate() => _ = new Allocator().Allocate<UseCase>(null!, default);
                public static void Confirm() => _ = new Allocator().Confirm(default, default);
                public static void Surrender() => _ = new Allocator().Surrender(default, default);
                public static void CreateValue() => _ = new Vehicle(0, null!);
                public static void CreateResult() => _ = new Find.Result(null!, null);

                public static bool RoundTrip()
                {
                    var (count, make, model) = new Vehicle(Count: 0, Make: "ABC");
                    var (resultMake, resultModel) = new Find.Result(Make: make, Model: model);
                    return count == 0 && resultMake == "ABC" && resultModel is null;
                }
            }
            """;

        Model model = Model.Undefined
            .For("Acme")
            .Named("Travel")
            .Defines(area => area
                .Named("Road")
                .Owns(component => component
                    .Named("Vehicle")
                    .AttributedWith((Name: "Count", Type: typeof(int)))
                    .AttributedWith((Name: "Make", Type: typeof(string)))
                    .AttributedWith(value => value.Named("Model").OfType(typeof(string), type => type.IsNullable(true)).DefaultedTo("default")))
                .ResponsibleFor(unit => unit
                    .Named("Car")
                    .Featuring(feature => feature
                        .Named("Find")
                        .IsNonMutational()
                        .Returning(result => result.Named("Make").OfType(typeof(string)))
                        .Returning(result => result.Named("Model").OfType(typeof(string), type => type.IsNullable(true))))));

        var services = new ServiceCollection();
        _ = services.AddMuComponents();
        using ServiceProvider provider = services.BuildServiceProvider();
        IModelNavigator navigator = provider.GetRequiredService<IModelNavigator>();
        File[] files = await navigator.Navigate<File>(model, CancellationToken.None).ToArrayAsync();
        File allocator = await new Domain.Allocator().Observe(TestData.Single.Car, CancellationToken.None).SingleAsync();
        File identity = await new Domain.Identity().Observe(TestData.Single.Identity, CancellationToken.None).SingleAsync();

        string[] sources =
        [
            consumer,
            allocator.Content,
            identity.Content,
            files.Single(file => file.Name == "Vehicle").Content,
            files.Single(file => file.Name == "Find.Result").Content,
        ];

        string assemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;

        var compilation = CSharpCompilation.Create(
            "GeneratedGuardTests",
            sources.Select(source => CSharpSyntaxTree.ParseText(source)),
            assemblies.Split(Path.PathSeparator).Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        using var stream = new MemoryStream();
        EmitResult emitted = compilation.Emit(stream);
        _ = await Assert.That(emitted.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)).IsEmpty();
        stream.Position = 0;

        return AssemblyLoadContext.Default.LoadFromStream(stream).GetType("Consumer", throwOnError: true)!;
    }
}