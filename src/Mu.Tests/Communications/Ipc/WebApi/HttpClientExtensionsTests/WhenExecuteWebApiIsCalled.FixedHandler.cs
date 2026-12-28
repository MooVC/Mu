namespace Mu.Communications.Ipc.WebApi.HttpClientExtensionsTests;

using System.Net;
using System.Text;

public sealed partial class WhenExecuteWebApiIsCalled
{
    private sealed class FixedHandler(HttpStatusCode status, string content, string? conflict = default) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = new HttpResponseMessage(status)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json"),
            };

            if (conflict is not null)
            {
                response.Headers.Add("mu-idempotency-conflict", conflict);
            }

            return Task.FromResult(response);
        }
    }
}