namespace Muify.ModelGeneratorTests;

using System.IO;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

public sealed partial class WhenInitializeIsCalled
{
    [Test]
    public async Task GivenTheCompilerHostThenTheGeneratorUsesASupportedImmutableAssembly()
    {
        // Arrange
        const string dependencyName = "System.Collections.Immutable";

        // Act
        AssemblyName compilerDependency = typeof(Compilation).Assembly.GetReferencedAssemblies()
            .Single(dependency => dependency.Name == dependencyName);

        AssemblyName generatorDependency = typeof(ModelGenerator).Assembly.GetReferencedAssemblies()
            .Single(dependency => dependency.Name == dependencyName);

        // Assert
        _ = await Assert.That(generatorDependency.Version!.Major <= compilerDependency.Version!.Major).IsTrue();
    }

    [Test]
    public async Task GivenAReferencedGeneratedDomainThenTheAccountOpenExecutableCompiles()
    {
        // Arrange
        const string domainAssemblyName = "MooVC.Testing.Modelling.Account";
        const string featureAssemblyName = "MooVC.Testing.Modelling.Account.Open";
        const string expectedProgramHint = "MooVC.Testing.Modelling.Account.Open.Program.g.cs";

        const string domainSource = """
            namespace MooVC.Testing.Modelling.Account;

            using System;
            using Muify.Domain;

            [Unit<Guid>]
            public sealed partial record Account
            {
                public Owner Owner { get; init; } = Owner.Unspecified;
            }

            public sealed partial record Owner(string Name)
            {
                public static readonly Owner Unspecified = new();

                private Owner()
                    : this(string.Empty)
                {
                }
            }
            """;

        const string featureSource = """
            namespace MooVC.Testing.Modelling.Account.Open;

            using Muify.Service;

            [Creational<Opened>]
            public sealed partial record Open
            {
                public Owner Owner { get; init; } = Owner.Unspecified;
            }
            """;

        var domain = CSharpCompilation.Create(
            domainAssemblyName,
            [CSharpSyntaxTree.ParseText(domainSource)],
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver domainDriver = CSharpGeneratorDriver.Create(
            new PostInitializationGenerator().AsSourceGenerator(),
            new ModelGenerator().AsSourceGenerator());

        domainDriver = domainDriver.RunGeneratorsAndUpdateCompilation(domain, out Compilation generatedDomain, out _);
        _ = await Assert.That(domainDriver.GetRunResult().Diagnostics).IsEmpty();
        using var domainStream = new MemoryStream();
        EmitResult domainResult = generatedDomain.Emit(domainStream);
        _ = await Assert.That(domainResult.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)).IsEmpty();
        domainStream.Position = 0;

        var feature = CSharpCompilation.Create(
            featureAssemblyName,
            [CSharpSyntaxTree.ParseText(featureSource)],
            _references.Append(MetadataReference.CreateFromStream(domainStream)),
            new CSharpCompilationOptions(OutputKind.ConsoleApplication));

        GeneratorDriver featureDriver = CSharpGeneratorDriver.Create(
            new PostInitializationGenerator().AsSourceGenerator(),
            new ModelGenerator().AsSourceGenerator());

        // Act
        featureDriver = featureDriver.RunGeneratorsAndUpdateCompilation(feature, out Compilation generatedFeature, out _);
        GeneratorDriverRunResult result = featureDriver.GetRunResult();
        using var featureStream = new MemoryStream();
        EmitResult featureResult = generatedFeature.Emit(featureStream);

        // Assert
        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert.That(featureResult.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)).IsEmpty();
        _ = await Assert.That(result.Results.SelectMany(generator => generator.GeneratedSources).Select(source => source.HintName)).Contains(expectedProgramHint);
        _ = await Assert.That(generatedFeature.GetEntryPoint(CancellationToken.None)).IsNotNull();
    }
}