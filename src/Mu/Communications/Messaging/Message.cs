namespace Mu.Communications.Messaging;

using System;
using Mu.Communications.Tracing;

/// <summary>
/// Base type for messages exchanged across Mu communication boundaries.
/// </summary>
/// <remarks>
/// Serialize the concrete message type. Each closed generic contract supplies its own
/// field numbers for the envelope and payload.
/// </remarks>
public abstract record Message
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Message"/> record.
    /// </summary>
    private protected Message()
    {
    }

    /// <summary>
    /// Gets the tracing ledger for the message.
    /// </summary>
    /// <value>The causation and correlation identifiers for this message.</value>
    public abstract Ledger Ledger { get; }

    /// <summary>
    /// Gets the time the message was prepared.
    /// </summary>
    /// <value>The timestamp assigned when the message was created.</value>
    public abstract DateTimeOffset PreparedAt { get; }
}