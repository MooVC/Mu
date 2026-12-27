namespace Muify.FileTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("content")]
    [Arguments("hint")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        string content = missing == nameof(content) ? default! : "public class Sample;";
        string hint = missing == nameof(hint) ? default! : "Sample";
        string expected = missing == nameof(content) ? File_Resources.ConstructorContentRequired : File_Resources.ConstructorHintRequired;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new File(content, hint));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankHintThenRejectsTheHint(string hint, Type expected)
    {
        // Arrange
        const string content = "public class Sample;";

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = new File(content, hint));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(hint));
        _ = await Assert.That(error.Message).StartsWith(File_Resources.ConstructorHintRequired);
    }
}