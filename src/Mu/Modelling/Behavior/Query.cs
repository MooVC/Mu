namespace Mu.Modelling.Behavior;

using ProtoBuf;

/// <summary>
/// Represents a non-mutational query use case.
/// </summary>
public abstract record Query
    : NonMutational
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Query"/> record with a new causal identifier.
    /// </summary>
    private protected Query()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Query"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected Query(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }
}