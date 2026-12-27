namespace Mu.Persistence.IdempotencyRequestTests;

using Light.GuardClauses.Exceptions;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    private const string Operation = "accounts.open";
    private const string Scope = "tenant";
    private const string Fingerprint = "original";

    [Test]
    [Arguments("operation")]
    [Arguments("scope")]
    [Arguments("fingerprint")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        string operation = missing == nameof(operation) ? default! : Operation;
        string scope = missing == nameof(scope) ? default! : Scope;
        string fingerprint = missing == nameof(fingerprint) ? default! : Fingerprint;

        string message = missing switch
        {
            nameof(operation) => IdempotencyRequest_Resources.ConstructorOperationRequired,
            nameof(scope) => IdempotencyRequest_Resources.ConstructorScopeRequired,
            _ => IdempotencyRequest_Resources.ConstructorFingerprintRequired,
        };

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new IdempotencyRequest(TestData.Identity, operation, scope, fingerprint));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(message);
    }

    [Test]
    [Arguments("operation", "", typeof(EmptyStringException))]
    [Arguments("operation", " ", typeof(WhiteSpaceStringException))]
    [Arguments("fingerprint", "", typeof(EmptyStringException))]
    [Arguments("fingerprint", " ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankInputThenIdentifiesTheArgument(string missing, string value, Type expected)
    {
        // Arrange
        string operation = missing == nameof(operation) ? value : Operation;
        string fingerprint = missing == nameof(fingerprint) ? value : Fingerprint;

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new IdempotencyRequest(TestData.Identity, operation, Scope, fingerprint));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenEmptyIdentityThenIdentifiesTheArgument()
    {
        // Arrange
        Guid identity = Guid.Empty;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() =>
            _ = new IdempotencyRequest(identity, Operation, Scope, Fingerprint));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error.Message).StartsWith(IdempotencyRequest_Resources.ConstructorIdentityRequired);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task GivenNonPositiveLifetimeThenIdentifiesTheArgument(int seconds)
    {
        // Arrange
        TimeSpan retention = TimeSpan.FromSeconds(seconds);

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new IdempotencyRequest(TestData.Identity, Operation, Scope, Fingerprint, retention));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(retention));
        _ = await Assert.That(error.Message).StartsWith(IdempotencyRequest_Resources.ConstructorRetentionPositiveRequired);
    }

    [Test]
    public async Task GivenScopeAndOperationWithDelimitersThenTheKeyPreservesTheirBoundaries()
    {
        // Arrange
        var original = new IdempotencyRequest(TestData.Identity, "account:open", "caller", Fingerprint);

        // Act
        var other = new IdempotencyRequest(TestData.Identity, "open", "caller:account", Fingerprint);
        var retry = new IdempotencyRequest(TestData.Identity, "account:open", "caller", "changed");

        // Assert
        _ = await Assert.That(other.Key).IsNotEqualTo(original.Key);
        _ = await Assert.That(retry.Key).IsEqualTo(original.Key);
    }
}