namespace Mu.ResultTests;

using System.ComponentModel.DataAnnotations;
using Mu.Testing;

public sealed class WhenImplicitOperatorFromValidationResultIsCalled
{
    [Test]
    public async Task GivenNullFailureWhenConvertingToContractThenIdentifiesTheArgument()
    {
        // Arrange
        ValidationResult failure = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Result.Failure)failure);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(failure));
    }

    [Test]
    public async Task GivenNullValidationResultThenIdentifiesTheArgument()
    {
        // Arrange
        ValidationResult failure = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Result<string>)failure);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(failure));
    }

    [Test]
    public async Task GivenFailureThenReturnsUnsuccessfulResult()
    {
        // Arrange
        ValidationResult failure = TestData.CreateFailure();

        // Act
        Result<string> result = failure;

        // Assert
        ValidationResult actual = await Assert.That(result.Failures).HasSingleItem();
        _ = await Assert.That(result.IsSuccessful).IsFalse();
        _ = await Assert.That(actual).IsSameReferenceAs(failure);
    }
}