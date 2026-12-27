namespace Mu.Modelling.OptionsTests;

using SyntaxOptions = MooVC.Syntax.CSharp.Options;

public sealed class WhenImplicitOperatorIsCalled
{
    [Test]
    public async Task GivenNullOptionsWhenConvertingToGithubOptionsThenRejectsTheSource()
    {
        // Arrange
        Options options = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Options.GithubOptions)options);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(options));
        _ = await Assert.That(error.Message).Contains("The model options must be provided.");
    }

    [Test]
    public async Task GivenNullOptionsWhenConvertingToSyntaxOptionsThenRejectsTheSource()
    {
        // Arrange
        Options options = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (SyntaxOptions)options);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(options));
        _ = await Assert.That(error.Message).Contains("The model options must be provided.");
    }
}