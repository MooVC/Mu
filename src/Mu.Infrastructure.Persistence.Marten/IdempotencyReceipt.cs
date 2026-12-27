namespace Mu.Infrastructure.Persistence.Marten;

using global::Marten.Schema;
using Light.GuardClauses;
using static Mu.Infrastructure.Persistence.Marten.IdempotencyReceipt_Resources;

/// <summary>
/// Stores a completed Mu operation for replay. Include this document in the Marten schema when deploying migrations explicitly.
/// </summary>
/// <param name="Id">The stream category and scoped request key.</param>
/// <param name="Fingerprint">The original request fingerprint.</param>
/// <param name="Data">The serialized result, including any validation failures.</param>
/// <param name="ExpiresAt">The expiry in database time, or <see langword="null"/> for indefinite retention.</param>
[DocumentAlias("mu_idempotency")]
public sealed record IdempotencyReceipt(string Id, string Fingerprint, string Data, DateTimeOffset? ExpiresAt)
{
    /// <summary>
    /// Gets the scoped document key used for lookup and coordination.
    /// </summary>
    /// <value>The stable key of the completed operation.</value>
    public string Id { get; init; } = Id.MustNotBeNullOrWhiteSpace(message: ConstructorIdRequired);

    /// <summary>
    /// Gets the original request fingerprint.
    /// </summary>
    /// <value>The fingerprint used to detect conflicting retries.</value>
    public string Fingerprint { get; init; } = Fingerprint.MustNotBeNullOrWhiteSpace(message: ConstructorFingerprintRequired);

    /// <summary>
    /// Gets the serialized result.
    /// </summary>
    /// <value>The value or validation failures to replay.</value>
    public string Data { get; init; } = Data.MustNotBeNullOrWhiteSpace(message: ConstructorDataRequired);
}