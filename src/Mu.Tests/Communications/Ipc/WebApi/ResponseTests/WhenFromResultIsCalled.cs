namespace Mu.Communications.Ipc.WebApi.ResponseTests;

using System.ComponentModel.DataAnnotations;
using System.Text.Json;

public sealed class WhenFromResultIsCalled
{
    private const string FailureMessage = "The request is invalid.";

    private const string MemberName = "Value";

    private const string SuccessfulValue = "A successful result.";

    [Test]
    public async Task GivenSuccessfulResultThenJsonRoundTripPreservesValue()
    {
        // Arrange
        Result<string> result = SuccessfulValue;

        // Act
        Response<string> response = Response.FromResult(result);
        string json = JsonSerializer.Serialize(response, WebApiJson.Options);
        Result<string> restored = JsonSerializer.Deserialize<Response<string>>(json, WebApiJson.Options)!.ToResult();

        // Assert
        _ = await Assert.That(restored.IsSuccessful).IsTrue();
        _ = await Assert.That(restored.Value).IsEqualTo(SuccessfulValue);
    }

    [Test]
    public async Task GivenValidationFailureThenJsonRoundTripPreservesMessageAndMembers()
    {
        // Arrange
        Result<string> result = new ValidationResult(FailureMessage, [MemberName]);

        // Act
        Response<string> response = Response.FromResult(result);
        string json = JsonSerializer.Serialize(response, WebApiJson.Options);
        Result<string> restored = JsonSerializer.Deserialize<Response<string>>(json, WebApiJson.Options)!.ToResult();

        // Assert
        _ = await Assert.That(restored.IsSuccessful).IsFalse();
        _ = await Assert.That(restored.Failures.Single().ErrorMessage).IsEqualTo(FailureMessage);
        _ = await Assert.That(restored.Failures.Single().MemberNames.Single()).IsEqualTo(MemberName);
    }

    [Test]
    public async Task GivenNullResultThenThrowsArgumentNullException()
    {
        // Arrange
        Result<string> result = default!;

        // Act
        Exception? exception = Capture(() => _ = Response.FromResult(result));

        // Assert
        _ = await Assert.That(exception).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)exception!).ParamName).IsEqualTo(nameof(result));
    }

    private static Exception? Capture(Action action)
    {
        try
        {
            action();

            return default;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}