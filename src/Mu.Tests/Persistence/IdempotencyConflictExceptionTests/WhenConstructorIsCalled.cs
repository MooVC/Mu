namespace Mu.Persistence.IdempotencyConflictExceptionTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenEmptyIdentityThenIdentifiesTheArgument()
    {
        // Arrange
        Guid identity = Guid.Empty;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() => _ = new IdempotencyConflictException(identity));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error.Message).StartsWith(IdempotencyConflictException_Resources.ConstructorIdentityRequired);
    }
}