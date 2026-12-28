namespace Muify.ModelGeneratorTests;

using System.Net.Http.Json;
using Mu.Communications.Ipc.WebApi;

public sealed partial class WhenInitializeIsCalled
{
    private sealed class LostReplyHandler : DelegatingHandler
    {
        public Guid CommittedIdentity { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

            if (CommittedIdentity != Guid.Empty || !response.IsSuccessStatusCode)
            {
                return response;
            }

            using (response)
            {
                Response<Guid>? reply = await response.Content.ReadFromJsonAsync<Response<Guid>>(cancellationToken);
                CommittedIdentity = reply!.ToResult().Value;

                throw new HttpRequestException(LostReplyMessage);
            }
        }
    }
}