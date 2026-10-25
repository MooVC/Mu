namespace Mu.Configuration;

public partial record Hosted
{
    /// <summary>
    /// Configures a hosted Web API service.
    /// </summary>
    public sealed record WebApiOptions
    {
        /// <summary>
        /// Gets the maximum request body size in bytes, or <see langword="null"/> for no limit.
        /// </summary>
        public long? MaxRequestBodySize { get; init; } = 30_000_000;

        /// <summary>
        /// Gets the port on which the Web API service listens.
        /// </summary>
        public int Port { get; init; } = 5000;
    }
}