namespace Mu.Infrastructure.Persistence.Marten.IdempotencyReceiptTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments(nameof(IdempotencyReceipt.Id), default, typeof(ArgumentNullException))]
    [Arguments(nameof(IdempotencyReceipt.Id), "", typeof(EmptyStringException))]
    [Arguments(nameof(IdempotencyReceipt.Id), " ", typeof(WhiteSpaceStringException))]
    [Arguments(nameof(IdempotencyReceipt.Fingerprint), default, typeof(ArgumentNullException))]
    [Arguments(nameof(IdempotencyReceipt.Fingerprint), "", typeof(EmptyStringException))]
    [Arguments(nameof(IdempotencyReceipt.Fingerprint), " ", typeof(WhiteSpaceStringException))]
    [Arguments(nameof(IdempotencyReceipt.Data), default, typeof(ArgumentNullException))]
    [Arguments(nameof(IdempotencyReceipt.Data), "", typeof(EmptyStringException))]
    [Arguments(nameof(IdempotencyReceipt.Data), " ", typeof(WhiteSpaceStringException))]
    public async Task GivenAMissingOrBlankValueThenIdentifiesTheArgument(string invalid, string? value, Type expected)
    {
        // Arrange
        string id = invalid == nameof(IdempotencyReceipt.Id) ? value! : "category:key";
        string fingerprint = invalid == nameof(IdempotencyReceipt.Fingerprint) ? value! : "original";
        string data = invalid == nameof(IdempotencyReceipt.Data) ? value! : "{}";

        string message = invalid switch
        {
            nameof(IdempotencyReceipt.Id) => IdempotencyReceipt_Resources.ConstructorIdRequired,
            nameof(IdempotencyReceipt.Fingerprint) => IdempotencyReceipt_Resources.ConstructorFingerprintRequired,
            _ => IdempotencyReceipt_Resources.ConstructorDataRequired,
        };

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = new IdempotencyReceipt(id, fingerprint, data, default));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(invalid);
        _ = await Assert.That(error.Message).StartsWith(message);
    }
}