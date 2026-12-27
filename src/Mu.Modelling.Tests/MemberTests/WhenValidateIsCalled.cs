namespace Mu.Modelling.MemberTests;

using System.ComponentModel.DataAnnotations;

public sealed class WhenValidateIsCalled
{
    [Test]
    public async Task GivenNullContextThenRejectsItEvenForAnUndefinedMember()
    {
        // Arrange
        ValidationContext validationContext = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Member.Undefined.Validate(validationContext));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(validationContext));
    }
}