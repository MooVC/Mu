namespace Muify.ModelGeneratorTests;

using System.Reflection;
using Mu.Modelling;

public sealed partial class WhenInitializeIsCalled
{
    [Test]
    public async Task GivenTheModelDependenciesThenTheGeneratorUsesASupportedGuardAssembly()
    {
        // Arrange
        const string dependencyName = "Ardalis.GuardClauses";

        // Act
        AssemblyName modelDependency = typeof(Model).Assembly.GetReferencedAssemblies()
            .Single(dependency => dependency.Name == dependencyName);

        AssemblyName generatorDependency = typeof(ModelGenerator).Assembly.GetReferencedAssemblies()
            .Single(dependency => dependency.Name == dependencyName);

        // Assert
        _ = await Assert.That(generatorDependency.Version!.Major <= modelDependency.Version!.Major).IsTrue();
    }

    [Test]
    [Arguments("Microsoft.CodeAnalysis")]
    [Arguments("Microsoft.CodeAnalysis.CSharp")]
    public async Task GivenTheNewerTestHostThenTheGeneratorReferencesTheVisualStudioCompilerBaseline(string dependencyName)
    {
        // Arrange
        var baseline = new Version(5, 0, 0, 0);

        // Act
        AssemblyName dependency = typeof(ModelGenerator).Assembly.GetReferencedAssemblies()
            .Single(reference => reference.Name == dependencyName);

        // Assert
        _ = await Assert.That(dependency.Version).IsEqualTo(baseline);
    }
}