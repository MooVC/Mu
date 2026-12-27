namespace Mu.Configuration;

public partial record Hosted
{
    /// <summary>
    /// Configures a hosted gRPC service.
    /// </summary>
    public sealed record GrpcOptions
    {
        /// <summary>
        /// Gets a value indicating whether detailed exception messages are sent to clients.
        /// </summary>
        /// <value><see langword="true"/> to include exception details in responses. The default is <see langword="false"/>.</value>
        public bool EnableDetailedErrors { get; init; }

        /// <summary>
        /// Gets the maximum received message size in bytes, or <see langword="null"/> for no limit.
        /// </summary>
        /// <value>A byte limit that defaults to 4 MiB. A null value disables the limit.</value>
        public int? MaxReceiveMessageSize { get; init; } = 4 * 1024 * 1024;

        /// <summary>
        /// Gets the maximum sent message size in bytes, or <see langword="null"/> for no limit.
        /// </summary>
        /// <value>A byte limit, or <see langword="null"/> for the default of no limit.</value>
        public int? MaxSendMessageSize { get; init; }

        /// <summary>
        /// Gets the port on which the gRPC service listens.
        /// </summary>
        /// <value>The TCP port for gRPC requests. The default is 50051.</value>
        public int Port { get; init; } = 50051;
    }
}