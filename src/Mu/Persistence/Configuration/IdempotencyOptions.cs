namespace Mu.Persistence.Configuration;

using Mu.Modelling.Behavior;

/// <summary>
/// Controls the identity and lifetime of mutation results. Register in the Mu container to override the defaults.
/// </summary>
public sealed record IdempotencyOptions
{
    /// <summary>
    /// Gets an optional stable name for each operation. The default is the full name of the request type.
    /// </summary>
    /// <value>A function that names the operation, or <see langword="null"/> to use the full request type name.</value>
    public Func<Mutational, string>? Operation { get; init; }

    /// <summary>
    /// Gets an optional trusted caller scope resolver. It runs on every attempt, including replays,
    /// and can reject unauthorized requests. Supply a tenant and caller key for application-specific identities.
    /// </summary>
    /// <value>A function that resolves the caller scope, or <see langword="null"/> to use the authenticated HTTP user or a shared anonymous scope.</value>
    public Func<Mutational, CancellationToken, ValueTask<string>>? ResolveScope { get; init; }

    /// <summary>
    /// Gets the lifetime of a completed result. Null keeps the result for the lifetime of the store.
    /// </summary>
    /// <value>A positive duration measured from completion, or <see langword="null"/> to keep results indefinitely.</value>
    public TimeSpan? Retention { get; init; }
}