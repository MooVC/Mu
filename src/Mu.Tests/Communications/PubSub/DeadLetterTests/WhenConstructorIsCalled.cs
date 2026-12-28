namespace Mu.Communications.PubSub.DeadLetterTests;

using Light.GuardClauses.Exceptions;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    private const string Failure = nameof(InvalidOperationException);

    [Test]
    [Arguments("position", 0)]
    [Arguments("position", -1)]
    [Arguments("attempts", 0)]
    [Arguments("attempts", -1)]
    public async Task GivenNonPositiveInputThenIdentifiesTheArgument(string invalid, int value)
    {
        // Arrange
        long position = invalid == nameof(position) ? value : 1;
        int attempts = invalid == nameof(attempts) ? value : 1;

        string expected = invalid == nameof(position)
            ? DeadLetter_Resources.ConstructorPositionRequired
            : DeadLetter_Resources.ConstructorAttemptsRequired;

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new DeadLetter(position, attempts, TestData.CommittedAt, Failure));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(invalid);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }

    [Test]
    public async Task GivenMissingTimestampThenIdentifiesTheArgument()
    {
        // Arrange
        DateTimeOffset failedAt = default;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() =>
            _ = new DeadLetter(1, 1, failedAt, Failure));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(failedAt));
        _ = await Assert.That(error.Message).StartsWith(DeadLetter_Resources.ConstructorFailedAtRequired);
    }

    [Test]
    [Arguments(null, typeof(ArgumentNullException))]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments(" ", typeof(WhiteSpaceStringException))]
    public async Task GivenMissingErrorThenIdentifiesTheArgument(string? error, Type expected)
    {
        // Act
        ArgumentException exception = Assert.Throws<ArgumentException>(() => _ = new DeadLetter(1, 1, TestData.CommittedAt, error!));

        // Assert
        _ = await Assert.That(exception.GetType()).IsEqualTo(expected);
        _ = await Assert.That(exception.ParamName).IsEqualTo(nameof(error));
        _ = await Assert.That(exception.Message).StartsWith(DeadLetter_Resources.ConstructorErrorRequired);
    }
}