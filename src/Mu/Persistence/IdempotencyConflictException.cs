namespace Mu.Persistence;

using Light.GuardClauses;
using MooVC;
using static Mu.Persistence.IdempotencyConflictException_Resources;

/// <summary>
/// A request identifier was reused with a different payload in the same operation and caller scope.
/// </summary>
public sealed class IdempotencyConflictException : InvalidOperationException
{
    /// <summary>Initializes an exception for an already committed request.</summary>
    /// <param name="identity">The conflicting use case identity.</param>
    public IdempotencyConflictException(Guid identity)
        : base(ConflictPayloadMismatch.Format(identity))
    {
        Identity = identity.MustNotBeDefault(message: ConstructorIdentityRequired);
    }

    /// <summary>Gets the original use case identity.</summary>
    public Guid Identity { get; }
}