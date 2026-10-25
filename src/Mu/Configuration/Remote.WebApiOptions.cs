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
        public Uri Address { get; init; } = new("http://localhost:5000");

        /// <summary>
        /// Gets the maximum buffered response size in bytes.
        /// </summary>
        public long MaxResponseContentBufferSize { get; init; } = int.MaxValue;

        /// <summary>
        /// Gets the time allowed for a remote call. Defaults to thirty seconds.
        /// </summary>
        public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
    }
}