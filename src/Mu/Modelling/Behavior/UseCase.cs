namespace Mu.Modelling.Behavior;

using ProtoBuf;

/// <summary>
/// Represents a request to execute a domain behavior.
/// </summary>
public abstract record UseCase
    : Causal
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="UseCase"/> record with a new causal identifier.
    /// </summary>
    private protected UseCase()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="UseCase"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    private protected UseCase(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }
}