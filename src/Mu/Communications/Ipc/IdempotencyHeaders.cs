namespace Mu.Communications.Ipc;

/// <summary>
/// Identifies Mu idempotency metadata shared by gRPC and Web API transports.
/// </summary>
public static class IdempotencyHeaders
{
    /// <summary>
    /// The original use case identity in GUID "D" format, sent as a gRPC trailer
    /// with AlreadyExists or an HTTP response header with status 409.
    /// </summary>
    public const string Conflict = "mu-idempotency-conflict";
}