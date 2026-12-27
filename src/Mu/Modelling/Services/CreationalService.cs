namespace Mu.Modelling.Services;

using System.Threading.Tasks;
using Light.GuardClauses;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence;
using static Mu.Modelling.Services.CreationalService_Resources;

/// <summary>
/// Executes creational use cases by allocating an identity, applying the mutation, and persisting <see langword="new"/> facts.
/// </summary>
/// <typeparam name="TAggregate">The type of aggregate to create.</typeparam>
/// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
/// <typeparam name="TUseCase">The type of creation request.</typeparam>
/// <param name="allocator">The allocator that reserves an identity for the new aggregate.</param>
/// <param name="root">The root that validates the mutation and proposes the resulting fact.</param>
/// <param name="store">The store that persists the initial facts.</param>
public sealed class CreationalService<TAggregate, TIdentity, TUseCase>(IAllocator<TIdentity> allocator, IRoot<TAggregate, TUseCase> root, IWriteStore<TAggregate, TIdentity> store)
    : IService<TUseCase, TIdentity>
    where TAggregate : Aggregate, new()
    where TIdentity : struct
    where TUseCase : Creational
{
    private readonly IAllocator<TIdentity> _allocator = allocator.MustNotBeNull(message: ConstructorAllocatorRequired);
    private readonly IRoot<TAggregate, TUseCase> _root = root.MustNotBeNull(message: ConstructorRootRequired);
    private readonly IWriteStore<TAggregate, TIdentity> _store = store.MustNotBeNull(message: ConstructorStoreRequired);

    /// <summary>
    /// Executes the creational use case.
    /// </summary>
    /// <param name="useCase">The creation request.</param>
    /// <param name="cancellationToken">The token used to cancel execution.</param>
    /// <returns>The allocated identity on success, or the validation failures.</returns>
    public async Task<Result<TIdentity>> Execute(TUseCase useCase, CancellationToken cancellationToken)
    {
        _ = useCase.MustNotBeNull(message: ExecuteUseCaseRequired);

        cancellationToken.ThrowIfCancellationRequested();

        TIdentity identity = await _allocator
            .Allocate(useCase, cancellationToken)
            .ConfigureAwait(false);

        Result<TAggregate> created;

        try
        {
            var aggregate = new TAggregate();

            created = await _root
                .Apply(aggregate, useCase, cancellationToken)
                .ConfigureAwait(false);

            if (created.IsSuccessful)
            {
                _ = await _store
                    .Save(created.Value, identity, cancellationToken)
                    .ConfigureAwait(false);

                return identity;
            }
        }
        catch
        {
            await _allocator
                .Surrender(identity, cancellationToken)
                .ConfigureAwait(false);

            throw;
        }

        await _allocator
            .Surrender(identity, cancellationToken)
            .ConfigureAwait(false);

        return created.Failures;
    }
}