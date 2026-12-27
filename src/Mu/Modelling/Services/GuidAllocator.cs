namespace Mu.Modelling.Services;

using System;
using Mu.Modelling.Behavior;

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
        var identifier = Guid.CreateVersion7(useCase.Proposed);

        return ValueTask.FromResult(identifier);
    }

    /// <inheritdoc/>
    public ValueTask Confirm(Guid identity, CancellationToken cancellationToken)
    {
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask Surrender(Guid identity, CancellationToken cancellationToken)
    {
        return ValueTask.CompletedTask;
    }
}