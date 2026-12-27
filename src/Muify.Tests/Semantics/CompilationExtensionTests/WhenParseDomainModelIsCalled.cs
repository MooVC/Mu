namespace Muify.Semantics.CompilationExtensionTests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using MooVC.Syntax;
using Mu.Modelling;

public sealed class WhenParseDomainModelIsCalled
{
    [Test]
    [Arguments("compilation")]
    [Arguments("feature")]
    [Arguments("names.Area")]
    [Arguments("names.Unit")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Compilation compilation = missing == nameof(compilation) ? default! : CSharpCompilation.Create("Mu.Bank.Account");
        Feature feature = missing == nameof(feature) ? default! : Feature.Undefined;
        Name area = missing == "names.Area" ? default! : (Name)"Bank";
        Name unit = missing == "names.Unit" ? default! : (Name)"Account";

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = compilation.ParseDomainModel(feature, (area, unit), CancellationToken.None));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenCancelledTokenThenStopsBeforeLookingForTheUnit()
    {
        // Arrange
        var compilation = CSharpCompilation.Create("Mu.Bank.Account");
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        OperationCanceledException error = Assert.Throws<OperationCanceledException>(() =>
            _ = compilation.ParseDomainModel(Feature.Undefined, ("Bank", "Account"), cancellation.Token));

        // Assert
        _ = await Assert.That(error.CancellationToken).IsEqualTo(cancellation.Token);
    }
}