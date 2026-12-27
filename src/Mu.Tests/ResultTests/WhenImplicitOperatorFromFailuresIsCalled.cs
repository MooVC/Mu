namespace Mu.ResultTests;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using Mu.Testing;

public sealed class WhenImplicitOperatorFromFailuresIsCalled
{
    [Test]
    public async Task GivenUninitializedFailuresThenIdentifiesTheArgument()
    {
        // Arrange
        ImmutableArray<ValidationResult> failures = default;

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = (Result<string>)failures);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(failures));
    }

    [Test]
    public async Task GivenFailuresThenReturnsUnsuccessfulResult()
    {
        // Arrange
        ValidationResult first = TestData.CreateFailure();
        ValidationResult second = TestData.CreateFailure(TestData.AlternateFailureMessage);
        ImmutableArray<ValidationResult> failures = [first, second];

        // Act
        Result<string> result = failures;

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsFalse();
        _ = await Assert.That(result.Failures).IsEquivalentTo(failures);
    }

    [Test]
    public async Task GivenEmptyFailuresThenIdentifiesTheArgument()
    {
        // Arrange
        ImmutableArray<ValidationResult> failures = [];

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = (Result<string>)failures);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(failures));
    }

    [Test]
    public async Task GivenNullFailureThenIdentifiesTheArgument()
    {
        // Arrange
        ValidationResult failure = default!;
        ImmutableArray<ValidationResult> failures = [TestData.CreateFailure(), failure];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Result<string>)failures);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(failure));
    }
}