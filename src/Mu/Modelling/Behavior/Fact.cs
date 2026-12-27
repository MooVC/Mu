namespace Mu.Modelling.Behavior;

using ProtoBuf;

/// <summary>
/// Represents a domain fact emitted as a consequence of a mutational use case.
/// </summary>
public abstract record Fact
    : Causal
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Fact"/> record with a new causal identifier.
    /// </summary>
    private protected Fact()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Fact"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected Fact(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }
}