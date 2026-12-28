namespace Mu.Communications.Ipc.WebApi.Composition.ContainerExtensionsTests;

using System.Net;

public sealed partial class WhenRegisterWebApiClientIsCalled
{
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? Header { get; private set; }

        public Uri? RecordedAddress { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            RecordedAddress = request.RequestUri;
            Header = request.Headers.GetValues(HeaderName).Single();

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}