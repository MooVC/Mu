namespace Mu.Communications.Ipc.WebApi.HttpClientExtensionsTests;

using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Mu.Communications.Tracing;
using Mu.Testing;

public sealed class WhenExecuteWebApiIsCalled
{
    private const string Endpoint = "/Modelling/Account/Open";

    private const string FailureMessage = "A validation failure.";

    private const string MemberName = "Name";

    private const string ResultValue = "A result value.";

    private const string IncompleteValue = "{\"isSuccessful\":true,\"failures\":[]}";

    private const string NullValue = "{\"isSuccessful\":true,\"failures\":[],\"value\":null}";

    private const string UnexpectedFailure = "{\"isSuccessful\":false,\"failures\":[],\"value\":null}";

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenApplicationResultThenRequestAndTraceIdentityAndResultArePreserved(bool failure)
    {
        // Arrange
        var request = new TestQuery();
        Result<string> result = failure ? new ValidationResult(FailureMessage, [MemberName]) : ResultValue;
        using var handler = new RecordingHandler(result);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var scribe = new Scribe();

        // Act
        Result<string> actual = await client.ExecuteWebApi<TestQuery, string>(Endpoint, request, scribe);
        TestQuery restored = JsonSerializer.Deserialize<TestQuery>(handler.Body!, WebApiJson.Options)!;

        // Assert
        _ = await Assert.That(handler.RecordedEndpoint!.AbsolutePath).IsEqualTo(Endpoint);
        _ = await Assert.That(restored.Identity).IsEqualTo(request.Identity);
        _ = await Assert.That(restored.Proposed).IsEqualTo(request.Proposed);
        _ = await Assert.That(handler.Body!.Contains("model", StringComparison.Ordinal)).IsFalse();
        _ = await Assert.That(handler.Causation).IsEqualTo(request.Identity.ToString("D"));
        _ = await Assert.That(handler.Correlation).IsEqualTo(request.Identity.ToString("D"));
        _ = await Assert.That(actual.IsSuccessful).IsEqualTo(!failure);

        if (failure)
        {
            _ = await Assert.That(actual.Failures.Single().ErrorMessage).IsEqualTo(FailureMessage);
            _ = await Assert.That(actual.Failures.Single().MemberNames.Single()).IsEqualTo(MemberName);
        }
        else
        {
            _ = await Assert.That(actual.Value).IsEqualTo(ResultValue);
        }
    }

    [Test]
    public async Task GivenCancelledRequestThenThrowsOperationCanceledException()
    {
        // Arrange
        using var handler = new RecordingHandler(ResultValue);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var scribe = new Scribe();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var request = new TestQuery();

        // Act
        Exception? exception = await Capture(() => client.ExecuteWebApi<TestQuery, string>(Endpoint, request, scribe, cancellation.Token));

        // Assert
        _ = await Assert.That(exception is OperationCanceledException).IsTrue();
    }

    [Test]
    [Arguments(HttpStatusCode.BadRequest, "<html>Invalid request</html>")]
    [Arguments(HttpStatusCode.BadRequest, "{}")]
    [Arguments(HttpStatusCode.OK, IncompleteValue)]
    [Arguments(HttpStatusCode.OK, NullValue)]
    [Arguments(HttpStatusCode.BadRequest, UnexpectedFailure)]
    [Arguments(HttpStatusCode.InternalServerError, "{}")]
    public async Task GivenTransportFailureOrMalformedResponseThenThrowsHttpRequestException(HttpStatusCode status, string content)
    {
        // Arrange
        using var handler = new FixedHandler(status, content);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var scribe = new Scribe();
        var request = new TestQuery();

        // Act
        Exception? exception = await Capture(() => client.ExecuteWebApi<TestQuery, string>(Endpoint, request, scribe));

        // Assert
        _ = await Assert.That(exception).IsTypeOf<HttpRequestException>();
        _ = await Assert.That(((HttpRequestException)exception!).StatusCode).IsEqualTo(status);
    }

    [Test]
    public async Task GivenMissingValueTypeValueThenThrowsHttpRequestException()
    {
        // Arrange
        using var handler = new FixedHandler(HttpStatusCode.OK, IncompleteValue);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost") };
        var scribe = new Scribe();
        var request = new TestQuery();

        // Act
        Exception? exception = default;

        try
        {
            _ = await client.ExecuteWebApi<TestQuery, Guid>(Endpoint, request, scribe);
        }
        catch (Exception failure)
        {
            exception = failure;
        }

        // Assert
        _ = await Assert.That(exception).IsTypeOf<HttpRequestException>();
    }

    [Test]
    public async Task GivenResponseExceedingBufferLimitThenThrowsHttpRequestException()
    {
        // Arrange
        const int bufferLimit = 1;
        using var handler = new FixedHandler(HttpStatusCode.OK, NullValue);

        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost"),
            MaxResponseContentBufferSize = bufferLimit,
        };

        var scribe = new Scribe();
        var request = new TestQuery();

        // Act
        Exception? exception = await Capture(() => client.ExecuteWebApi<TestQuery, string>(Endpoint, request, scribe));

        // Assert
        _ = await Assert.That(exception).IsTypeOf<HttpRequestException>();
    }

    [Test]
    public async Task GivenRemoteDeadlineWhenExceededThenThrowsOperationCanceledException()
    {
        // Arrange
        const int timeoutMilliseconds = 100;
        using var handler = new WaitingHandler();

        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost"),
            Timeout = TimeSpan.FromMilliseconds(timeoutMilliseconds),
        };

        var scribe = new Scribe();
        var request = new TestQuery();

        // Act
        Exception? exception = await Capture(() => client.ExecuteWebApi<TestQuery, string>(Endpoint, request, scribe));

        // Assert
        _ = await Assert.That(exception is OperationCanceledException).IsTrue();
    }

    private static async Task<Exception?> Capture(Func<Task<Result<string>>> action)
    {
        try
        {
            _ = await action();

            return default;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private sealed class FixedHandler(HttpStatusCode status, string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class RecordingHandler(Result<string> result) : HttpMessageHandler
    {
        public string? Body { get; private set; }

        public string? Causation { get; private set; }

        public string? Correlation { get; private set; }

        public Uri? RecordedEndpoint { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            Causation = request.Headers.GetValues(CallContextExtensions.CausationHeader).Single();
            Correlation = request.Headers.GetValues(CallContextExtensions.CorrelationHeader).Single();
            RecordedEndpoint = request.RequestUri;

            return new(result.IsSuccessful ? HttpStatusCode.OK : HttpStatusCode.BadRequest)
            {
                Content = JsonContent.Create(Response.FromResult(result), options: WebApiJson.Options),
            };
        }
    }

    private sealed class WaitingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}