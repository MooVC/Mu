namespace Mu.Configuration;

public partial record Remote
{
    /// <summary>
    /// Configures a client consuming a remote Web API service.
    /// </summary>
    public sealed record WebApiOptions
    {
        /// <summary>
        /// Gets the address of the remote Web API service.
        /// </summary>
        /// <value>The base URI of the service.</value>
        public Uri Address { get; init; } = new("http://localhost:5000");

        /// <summary>
        /// Gets the maximum buffered response size in bytes.
        /// </summary>
        /// <value>The maximum number of response bytes that may be held in memory.</value>
        public long MaxResponseContentBufferSize { get; init; } = int.MaxValue;

        /// <summary>
        /// Gets the time allowed for a remote call. Defaults to thirty seconds.
        /// </summary>
        /// <value>The maximum duration of a call, including network delays.</value>
        public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
    }
}