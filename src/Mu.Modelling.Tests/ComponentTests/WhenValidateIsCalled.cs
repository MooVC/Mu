namespace Mu.Modelling.ComponentTests;

using System.ComponentModel.DataAnnotations;

public sealed class WhenValidateIsCalled
{
    [Test]
    public async Task GivenNullContextThenRejectsItEvenForAnUndefinedComponent()
    {
        // Arrange
        ValidationContext validationContext = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Component.Undefined.Validate(validationContext));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(validationContext));
    }
}