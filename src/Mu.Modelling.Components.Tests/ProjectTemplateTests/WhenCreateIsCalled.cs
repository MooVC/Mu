namespace Mu.Modelling.Components.ProjectTemplateTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenCreateIsCalled
{
    [Test]
    [Arguments("description")]
    [Arguments("name")]
    [Arguments("references")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Description description = missing == nameof(description) ? default! : Description.Undescribed;
        string name = missing == nameof(name) ? default! : "Sample";
        string[] references = missing == nameof(references) ? default! : [];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => ProjectTemplate.Create(description, name, references));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankNameThenIdentifiesTheArgument(string name, Type expected)
    {
        // Arrange
        Description description = Description.Undescribed;

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => ProjectTemplate.Create(description, name, []));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
    }

    [Test]
    [Arguments(null, typeof(ArgumentNullException))]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenInvalidProjectReferenceThenIdentifiesTheReference(string? reference, Type expected)
    {
        // Arrange
        const string name = "Sample";
        string[] references = [reference!];

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => ProjectTemplate.Create(Description.Undescribed, name, references));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(reference));
    }
}