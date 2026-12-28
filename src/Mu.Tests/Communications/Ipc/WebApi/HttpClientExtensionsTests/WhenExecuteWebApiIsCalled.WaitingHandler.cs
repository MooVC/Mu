namespace Mu.Communications.Ipc.WebApi.HttpClientExtensionsTests;

using System.Net;

public sealed partial class WhenExecuteWebApiIsCalled
{
    private sealed class WaitingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}