namespace Mu.Modelling.Behavior;

/// <summary>
/// Represents a mutational use case that transitions existing aggregate state.
/// </summary>
public abstract record Transitional
    : Mutational
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Transitional"/> record with a new causal identifier.
    /// </summary>
    private protected Transitional()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Transitional"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected Transitional(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }
}