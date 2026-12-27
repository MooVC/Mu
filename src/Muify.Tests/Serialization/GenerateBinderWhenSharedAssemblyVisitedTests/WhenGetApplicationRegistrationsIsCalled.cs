namespace Muify.Serialization.GenerateBinderWhenSharedAssemblyVisitedTests;

using MooVC.Syntax.CSharp;

public sealed class WhenGetApplicationRegistrationsIsCalled
{
    [Test]
    public async Task GivenMissingBindersThenIdentifiesTheArgument()
    {
        // Arrange
        IEnumerable<Qualification> binders = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = GenerateBinderWhenSharedAssemblyVisited.GetApplicationRegistrations(binders));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(binders));
    }
}