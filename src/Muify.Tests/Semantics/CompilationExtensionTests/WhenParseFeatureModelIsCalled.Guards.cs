namespace Muify.Semantics.CompilationExtensionTests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using MooVC.Syntax;

public sealed partial class WhenParseFeatureModelIsCalled
{
    [Test]
    [Arguments("compilation")]
    [Arguments("names.Area")]
    [Arguments("names.Feature")]
    [Arguments("names.Unit")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Compilation compilation = missing == nameof(compilation) ? default! : CSharpCompilation.Create(AssemblyName);
        Name area = missing == "names.Area" ? default! : (Name)"Mechanics";
        Name feature = missing == "names.Feature" ? default! : (Name)"Register";
        Name unit = missing == "names.Unit" ? default! : (Name)"Car";

        string expected = missing switch
        {
            "names.Area" => CompilationExtensions_Resources.ParseFeatureModelAreaNameRequired,
            "names.Feature" => CompilationExtensions_Resources.ParseFeatureModelFeatureNameRequired,
            "names.Unit" => CompilationExtensions_Resources.ParseFeatureModelUnitNameRequired,
            _ => CompilationExtensions_Resources.ParseFeatureModelCompilationRequired,
        };

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = compilation.ParseFeatureModel((area, feature, unit)));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }
}