namespace Mu.Modelling.MemberTests;

using MooVC.Syntax;

public sealed class WhenImplicitOperatorIsCalled
{
    [Test]
    [Arguments(nameof(Member.Description))]
    [Arguments(nameof(Member.Name))]
    public async Task GivenMissingTupleElementThenIdentifiesTheElement(string missing)
    {
        // Arrange
        Description description = missing == nameof(Member.Description) ? default! : Description.Undescribed;
        Name name = missing == nameof(Member.Name) ? default! : (Name)"Value";
        (Description Description, Name Name) member = (description, name);

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Member)member);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo($"{nameof(member)}.{missing}");
    }

    [Test]
    public async Task GivenNullNameWhenConvertingToMemberThenRejectsTheSource()
    {
        // Arrange
        Name name = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Member)name);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
        _ = await Assert.That(error.Message).Contains("The member name must be provided.");
    }
}