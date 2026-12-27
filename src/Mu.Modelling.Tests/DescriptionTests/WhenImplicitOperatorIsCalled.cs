namespace Mu.Modelling.DescriptionTests;

using MooVC.Syntax;

public sealed class WhenImplicitOperatorIsCalled
{
    [Test]
    public async Task GivenNullDescriptionWhenConvertingToSnippetThenRejectsTheSource()
    {
        // Arrange
        Description description = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Snippet)description);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(description));
        _ = await Assert.That(error.Message).Contains("The description must be provided.");
    }
}