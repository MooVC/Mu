namespace Mu.ResultTests;

using System.ComponentModel.DataAnnotations;

public sealed class WhenImplicitOperatorFromFailureIsCalled
{
    [Test]
    public async Task GivenNullFailureThenIdentifiesTheArgument()
    {
        // Arrange
        Result.Failure failure = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (ValidationResult)failure);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(failure));
    }
}