namespace Mu.Persistence.IdempotencyResultTests;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Mu.Modelling.State;
using Mu.Testing;

public sealed class WhenSerializeIsCalled
{
    [Test]
    public async Task GivenMissingResultThenIdentifiesTheArgument()
    {
        // Arrange
        Result<Guid> result = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = IdempotencyResult.Serialize(result));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(result));
        _ = await Assert.That(error.Message).StartsWith(IdempotencyResult_Resources.SerializeResultRequired);
    }

    [Test]
    public async Task GivenValidationFailuresThenPreservesMessagesAndMemberNamesInOrder()
    {
        // Arrange
        string[] members = ["Account", "Name"];

        ImmutableArray<ValidationResult> failures =
        [
            new(TestData.FailureMessage, members),
            new(TestData.AlternateFailureMessage),
        ];

        // Act
        string data = IdempotencyResult.Serialize<Guid>(failures);
        Result<Guid> replay = IdempotencyResult.Deserialize<Guid>(data);

        // Assert
        _ = await Assert.That(replay.IsSuccessful).IsFalse();
        _ = await Assert.That(replay.Failures.Length).IsEqualTo(failures.Length);
        _ = await Assert.That(replay.Failures[0].ErrorMessage).IsEqualTo(TestData.FailureMessage);
        _ = await Assert.That(replay.Failures[0].MemberNames.SequenceEqual(members)).IsTrue();
        _ = await Assert.That(replay.Failures[1].ErrorMessage).IsEqualTo(TestData.AlternateFailureMessage);
        _ = await Assert.That(replay.Failures[1].MemberNames).IsEmpty();
    }

    [Test]
    public async Task GivenValidationFailureThenSkipsConstructingAnInvalidDefaultReference()
    {
        // Arrange
        Result<Reference<Guid>> result = TestData.CreateFailure();

        // Act
        string data = IdempotencyResult.Serialize(result);
        Result<Reference<Guid>> replay = IdempotencyResult.Deserialize<Reference<Guid>>(data);

        // Assert
        _ = await Assert.That(replay.IsSuccessful).IsFalse();
        _ = await Assert.That(replay.Failures.Single().ErrorMessage).IsEqualTo(TestData.FailureMessage);
    }

    [Test]
    public async Task GivenValueWithPublicFieldsThenRestoresTheOriginalFields()
    {
        // Arrange
        (Guid Identity, int Value) original = (TestData.Identity, TestData.FactValue);

        // Act
        string data = IdempotencyResult.Serialize<(Guid, int)>(original);
        Result<(Guid, int)> replay = IdempotencyResult.Deserialize<(Guid, int)>(data);

        // Assert
        _ = await Assert.That(replay.Value).IsEqualTo(original);
    }

    [Test]
    public async Task GivenAValueThatLosesDataOnReplayThenRejectsTheResult()
    {
        // Arrange
        Result<ReadOnlyValue> result = new ReadOnlyValue(TestData.FactValue);

        // Act
        JsonException error = Assert.Throws<JsonException>(() => _ = IdempotencyResult.Serialize(result));

        // Assert
        _ = await Assert.That(error.Message).IsNotNullOrWhiteSpace();
    }

    private sealed class ReadOnlyValue(int value)
    {
        public ReadOnlyValue()
            : this(default)
        {
        }

        public int Value { get; } = value;
    }
}