namespace Mu.Persistence.IdempotencyResultTests;

using System.Text.Json;
using Light.GuardClauses.Exceptions;

public sealed class WhenDeserializeIsCalled
{
    [Test]
    [Arguments(null, typeof(ArgumentNullException))]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenMissingDataThenIdentifiesTheArgument(string? data, Type expected)
    {
        // Arrange, Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = IdempotencyResult.Deserialize<Guid>(data!));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(data));
        _ = await Assert.That(error.Message).StartsWith(IdempotencyResult_Resources.DeserializeDataRequired);
    }

    [Test]
    [Arguments("null")]
    [Arguments("{}")]
    [Arguments("""{"IsSuccessful":true,"Failures":[]}""")]
    [Arguments("""{"IsSuccessful":false,"Failures":[],"Value":0}""")]
    [Arguments("""{"IsSuccessful":true,"Failures":[{"ErrorMessage":"failed","MemberNames":[]}],"Value":0}""")]
    [Arguments("""{"IsSuccessful":false,"Failures":[{}],"Value":null}""")]
    [Arguments("""{"IsSuccessful":false,"Failures":[null],"Value":null}""")]
    public async Task GivenInvalidReceiptThenRejectsTheData(string data)
    {
        // Arrange, Act
        JsonException error = Assert.Throws<JsonException>(() => _ = IdempotencyResult.Deserialize<int>(data));

        // Assert
        _ = await Assert.That(error.Message).IsNotNullOrWhiteSpace();
    }

    [Test]
    public async Task GivenMissingReferenceValueThenRejectsTheData()
    {
        // Arrange
        const string data = """{"IsSuccessful":true,"Failures":[],"Value":null}""";

        // Act
        JsonException error = Assert.Throws<JsonException>(() => _ = IdempotencyResult.Deserialize<string>(data));

        // Assert
        _ = await Assert.That(error.Message).IsNotNullOrWhiteSpace();
    }
}