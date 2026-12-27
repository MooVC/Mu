namespace Mu.Modelling.IdentityTests;

using MooVC.Syntax.CSharp;

public sealed class WhenImplicitOperatorIsCalled
{
    [Test]
    public async Task GivenNullComponentWhenConvertingToIdentityThenRejectsTheSource()
    {
        // Arrange
        Component component = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Identity)component);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(component));
        _ = await Assert.That(error.Message).Contains("The component must be provided.");
    }

    [Test]
    public async Task GivenNullQualificationWhenConvertingToIdentityThenRejectsTheSource()
    {
        // Arrange
        Qualification type = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Identity)type);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
        _ = await Assert.That(error.Message).Contains("The type qualification must be provided.");
    }

    [Test]
    public async Task GivenNullIdentityWhenConvertingToComponentThenRejectsTheSource()
    {
        // Arrange
        Identity identity = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Component)identity);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error.Message).Contains("The identity must be provided.");
    }

    [Test]
    public async Task GivenNullIdentityWhenConvertingToQualificationThenRejectsTheSource()
    {
        // Arrange
        Identity identity = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Qualification)identity);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error.Message).Contains("The identity must be provided.");
    }
}