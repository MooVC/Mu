namespace Mu.Persistence.Configuration;

using System;

/// <summary>
/// Selects the persistence provider for aggregate writes.
/// </summary>
public sealed class WriteStoreOptions
{
    /// <summary>
    /// The options used when the application omits the write store configuration.
    /// </summary>
    public static readonly WriteStoreOptions Default = new();

    /// <summary>
    /// Gets the configured write store type.
    /// </summary>
    /// <value>The provider name. The default is <c>InMemory</c>.</value>
    public WriteStoreType Type { get; init; } = InMemoryStream<Guid>.InMemory;
}