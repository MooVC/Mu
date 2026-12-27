namespace Mu.Modelling.Behavior;

using Mu.Modelling;

/// <summary>
/// Base abstraction for domain messages that capture cause and model context.
/// </summary>
public abstract record Causal
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Causal"/> record with a new identifier and the current UTC time.
    /// </summary>
    private protected Causal()
        : this(DateTimeOffset.UtcNow)
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Causal"/> record with existing trace metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected Causal(Guid identity, DateTimeOffset proposed)
    {
        Identity = identity;
        Proposed = proposed;
    }

    private Causal(DateTimeOffset proposed)
        : this(Guid.CreateVersion7(proposed), proposed)
    {
    }

    /// <summary>
    /// Gets the causal identity for the message.
    /// </summary>
    /// <value>The identifier assigned when the message was proposed.</value>
    public Guid Identity { get; protected init; }

    /// <summary>
    /// Gets the time at which the message was proposed.
    /// </summary>
    /// <value>The original proposal timestamp.</value>
    public DateTimeOffset Proposed { get; protected init; }

    /// <summary>
    /// Gets the aggregate model associated with the message.
    /// </summary>
    /// <value>The representation of the aggregate type associated with this message.</value>
    public abstract Representation Model { get; }
}