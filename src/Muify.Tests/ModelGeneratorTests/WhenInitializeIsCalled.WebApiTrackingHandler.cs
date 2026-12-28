namespace Muify.ModelGeneratorTests;

public sealed partial class WhenInitializeIsCalled
{
    private sealed class WebApiTrackingHandler : DelegatingHandler
    {
        private readonly string _headerName;

        public WebApiTrackingHandler(string headerName)
        {
            _headerName = headerName;
        }

        public TaskCompletionSource Delayed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<string> Headers { get; } = [];

        public bool WaitForCancellation { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Headers.Add(request.Headers.GetValues(_headerName).Single());

            if (WaitForCancellation)
            {
                Delayed.SetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}