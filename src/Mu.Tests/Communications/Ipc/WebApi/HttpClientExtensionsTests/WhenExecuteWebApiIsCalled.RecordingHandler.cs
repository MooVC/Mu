namespace Mu.Communications.Ipc.WebApi.HttpClientExtensionsTests;

using System.Net;
using System.Net.Http.Json;
using Mu.Communications.Tracing;

public sealed partial class WhenExecuteWebApiIsCalled
{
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
}