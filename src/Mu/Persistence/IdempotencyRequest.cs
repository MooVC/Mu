namespace Mu.Persistence;

using System.Security.Cryptography;
using System.Text.Json;
using Light.GuardClauses;
using static Mu.Persistence.IdempotencyRequest_Resources;

/// <summary>
/// Identifies one logical mutation independently of the transport or tracing context.
/// </summary>
public sealed class IdempotencyRequest
{
    /// <summary>
    /// Creates a key from the trusted caller scope, stable operation name and original request identifier.
    /// </summary>
    /// <param name="identity">The original use case identity.</param>
    /// <param name="operation">A stable name for the mutation.</param>
    /// <param name="scope">The trusted tenant and caller scope, or an empty string for a shared scope.</param>
    /// <param name="fingerprint">A digest of the request payload, including any transition target.</param>
    /// <param name="retention">The time to retain a completed result, or null for no expiry.</param>
    public IdempotencyRequest(Guid identity, string operation, string scope, string fingerprint, TimeSpan? retention = default)
    {
        Identity = identity.MustNotBeDefault(message: ConstructorIdentityRequired);
        _ = operation.MustNotBeNullOrWhiteSpace(message: ConstructorOperationRequired);
        _ = scope.MustNotBeNull(message: ConstructorScopeRequired);
        Fingerprint = fingerprint.MustNotBeNullOrWhiteSpace(message: ConstructorFingerprintRequired);

        if (retention is TimeSpan duration)
        {
            _ = duration.MustBePositive(static retention => new ArgumentOutOfRangeException(nameof(retention), retention, ConstructorRetentionPositiveRequired));
        }

        Retention = retention;

        // A JSON array preserves the boundaries even if a scope or operation contains a separator.
        byte[] key = JsonSerializer.SerializeToUtf8Bytes(new[] { scope, operation, identity.ToString("D") });
        Key = Convert.ToHexString(SHA256.HashData(key));
    }

    /// <summary>Gets the fingerprint used to distinguish a retry from conflicting input.</summary>
    /// <value>The digest of the request payload compared on each retry.</value>
    public string Fingerprint { get; }

    /// <summary>Gets the original use case identity.</summary>
    /// <value>The identifier shared by all attempts of the same logical mutation.</value>
    public Guid Identity { get; }

    /// <summary>Gets the opaque storage key for this operation, caller and request.</summary>
    /// <value>The hexadecimal SHA-256 digest of the caller scope, operation name and request identity.</value>
    public string Key { get; }

    /// <summary>Gets the retention period measured from completion, or null for no expiry.</summary>
    /// <value>The lifetime of a completed result, or <see langword="null"/> if it never expires.</value>
    public TimeSpan? Retention { get; }
}