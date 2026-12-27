namespace Mu.Modelling.Behavior;

using ProtoBuf;

/// <summary>
/// Represents a use case that observes state without mutation.
/// </summary>
public abstract record NonMutational
    : UseCase
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="NonMutational"/> record with a new causal identifier.
    /// </summary>
    private protected NonMutational()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="NonMutational"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected NonMutational(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }
}