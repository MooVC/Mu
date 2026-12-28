namespace Mu.Infrastructure.Persistence.Marten.DeliveryReceiptTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments(default, typeof(ArgumentNullException))]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments(" ", typeof(WhiteSpaceStringException))]
    public async Task GivenAnInvalidScopeThenIdentifiesTheScope(string? scope, Type expected)
    {
        // Arrange
        const int attempts = 1;
        const long position = 1;

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new DeliveryReceipt(scope!, position, attempts, DateTimeOffset.UnixEpoch));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(DeliveryReceipt.Scope));
        _ = await Assert.That(error.Message).StartsWith(DeliveryReceipt_Resources.ConstructorScopeRequired);
    }

    [Test]
    [Arguments(0L, 1, nameof(DeliveryReceipt.Position))]
    [Arguments(-1L, 1, nameof(DeliveryReceipt.Position))]
    [Arguments(1L, 0, nameof(DeliveryReceipt.Attempts))]
    [Arguments(1L, -1, nameof(DeliveryReceipt.Attempts))]
    public async Task GivenANonPositiveValueThenIdentifiesTheArgument(long position, int attempts, string invalid)
    {
        // Arrange
        string expected = invalid == nameof(DeliveryReceipt.Position)
            ? DeliveryReceipt_Resources.ConstructorPositionRequired
            : DeliveryReceipt_Resources.ConstructorAttemptsRequired;

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new DeliveryReceipt("balance", position, attempts, DateTimeOffset.UnixEpoch));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(invalid);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }
}