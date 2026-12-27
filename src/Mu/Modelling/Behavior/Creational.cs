namespace Mu.Modelling.Behavior;

using ProtoBuf;

/// <summary>
/// Represents a mutational use case that creates a <see langword="new"/> aggregate instance.
/// </summary>
public abstract record Creational
    : Mutational
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Creational"/> record with a new causal identifier.
    /// </summary>
    private protected Creational()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Creational"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected Creational(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }
}