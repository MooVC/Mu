namespace Mu.Modelling.Components.Syntax.Project.ProjectExtensionsTests;

using MooVC.Syntax.Project;

public sealed class WhenDescribedAsIsCalled
{
    [Test]
    [Arguments("project")]
    [Arguments("description")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Project project = missing == nameof(project) ? default! : Project.Undefined;
        Description description = missing == nameof(description) ? default! : Description.Undescribed;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => project.DescribedAs(description));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}