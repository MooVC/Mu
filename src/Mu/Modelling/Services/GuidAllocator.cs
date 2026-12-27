namespace Mu.Modelling.Services;

using System;
using Light.GuardClauses;
using Mu.Modelling.Behavior;
using static Mu.Modelling.Services.GuidAllocator_Resources;

/// <summary>
/// An allocator that generates GUIDs for use cases.
/// </summary>
public sealed class GuidAllocator
    : IAllocator<Guid>
{
    /// <inheritdoc />
    public ValueTask<Guid> Allocate<TUseCase>(TUseCase useCase, CancellationToken cancellationToken)
        where TUseCase : UseCase
    {
        _ = useCase.MustNotBeNull(message: AllocateUseCaseRequired);

        cancellationToken.ThrowIfCancellationRequested();

        var identifier = Guid.CreateVersion7(useCase.Proposed);

        return ValueTask.FromResult(identifier);
    }

    /// <inheritdoc/>
    public ValueTask Confirm(Guid identity, CancellationToken cancellationToken)
    {
        return Complete(identity, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask Surrender(Guid identity, CancellationToken cancellationToken)
    {
        return Complete(identity, cancellationToken);
    }

    private static ValueTask Complete(Guid identity, CancellationToken cancellationToken)
    {
        _ = identity.MustNotBeDefault(message: CompleteIdentityRequired);

        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.CompletedTask;
    }
}