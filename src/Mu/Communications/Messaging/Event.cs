namespace Mu.Communications.Messaging;

using Mu.Modelling.Behavior;
using Mu.Modelling.State;

/// <summary>
/// Base type for asynchronous event messages that carry facts.
/// </summary>
public abstract record Event
    : Message
{
    private protected Event()
    {
    }

    /// <summary>
    /// Gets the time the fact was committed to persistence.
    /// </summary>
    public abstract DateTimeOffset CommittedAt { get; }

    /// <summary>
    /// Gets the fact carried by the event.
    /// </summary>
    public abstract Fact Fact { get; }

    /// <summary>
    /// Gets the committed stream revision supplied by the event's origin.
    /// </summary>
    internal abstract Revision Revision { get; }
}