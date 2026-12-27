namespace Mu.Modelling.Behavior;

using ProtoBuf;

/// <summary>
/// Represents a use case that mutates aggregate state.
/// </summary>
public abstract record Mutational
    : UseCase
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Mutational"/> record with a new causal identifier.
    /// </summary>
    private protected Mutational()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Mutational"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected Mutational(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }
}