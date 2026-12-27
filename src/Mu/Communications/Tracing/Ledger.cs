namespace Mu.Communications.Tracing;

using System.Text.Json.Serialization;
using Light.GuardClauses;
using ProtoBuf;
using static Mu.Communications.Tracing.Ledger_Resources;

/// <summary>
/// Tracks causation and correlation identifiers across message flow.
/// </summary>
[ProtoContract]
public readonly record struct Ledger
{
    /// <summary>
    /// Initializes a <see langword="new"/> root ledger where causation and correlation are the same.
    /// </summary>
    /// <param name="causation">The identifier used for both causation and correlation.</param>
    internal Ledger(Guid causation)
        : this(causation, causation)
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> ledger with explicit causation and correlation identifiers.
    /// </summary>
    /// <param name="causation">The immediate cause of the message.</param>
    /// <param name="correlation">The identifier shared by all messages in the chain.</param>
    [JsonConstructor]
    internal Ledger(Guid causation, Guid correlation)
    {
        Causation = causation;
        Correlation = correlation;
    }

    /// <summary>
    /// Gets the causation identifier for the current message.
    /// </summary>
    /// <value>The identity of the immediate cause.</value>
    [ProtoMember(1, Name = nameof(Causation))]
    public Guid Causation { get; }

    /// <summary>
    /// Gets the correlation identifier for the message chain.
    /// </summary>
    /// <value>The identifier shared by all messages in the chain.</value>
    [ProtoMember(2, Name = nameof(Correlation))]
    public Guid Correlation { get; }

    /// <summary>
    /// Gets a value indicating whether the current message started the correlation chain.
    /// </summary>
    /// <value><see langword="true"/> when the causation and correlation identifiers are equal.</value>
    [ProtoIgnore]
    public bool IsInitiator => Causation == Correlation;

    /// <summary>
    /// Creates the next ledger in the chain with a <see langword="new"/> causation identifier.
    /// </summary>
    /// <param name="causation">The identity of the immediate cause of the next message.</param>
    /// <returns>A ledger with the supplied cause and the existing correlation identifier.</returns>
    public Ledger Next(Guid causation)
    {
        _ = causation.MustNotBeDefault(message: NextCausationRequired);

        return new Ledger(causation, Correlation);
    }
}