namespace Mu.Modelling.Services;

using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Light.GuardClauses;
using MooVC;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence;
using static Mu.Modelling.Services.TransitionalService_Resources;

/// <summary>
/// Executes transitional use cases by loading a target aggregate, applying the mutation, and persisting resulting facts.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type to update.</typeparam>
/// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
/// <typeparam name="TUseCase">The type of transition request.</typeparam>
/// <param name="root">The root that validates the mutation and proposes the resulting fact.</param>
/// <param name="store">The store used to load the target revision and persist the change.</param>
public sealed class TransitionalService<TAggregate, TIdentity, TUseCase>(IRoot<TAggregate, TUseCase> root, IWriteStore<TAggregate, TIdentity> store)
    : IService<TUseCase, Revision>
    where TAggregate : Aggregate, new()
    where TIdentity : struct
    where TUseCase : Transitional<TAggregate, TIdentity>
{
    private readonly IRoot<TAggregate, TUseCase> _root = root.MustNotBeNull(message: ConstructorRootRequired);
    private readonly IWriteStore<TAggregate, TIdentity> _store = store.MustNotBeNull(message: ConstructorStoreRequired);

    /// <summary>
    /// Executes the transitional use case.
    /// </summary>
    /// <param name="useCase">The transition request identifying the aggregate and target revision.</param>
    /// <param name="cancellationToken">The token used to cancel execution.</param>
    /// <returns>The committed revision on success, or the validation failures.</returns>
    public async Task<Result<Revision>> Execute(TUseCase useCase, CancellationToken cancellationToken)
    {
        _ = useCase.MustNotBeNull(message: ExecuteUseCaseRequired);

        cancellationToken.ThrowIfCancellationRequested();

        TAggregate? aggregate = await _store
            .Get(useCase.Target.Identity, useCase.Target.Revision, cancellationToken)
            .ConfigureAwait(false);

        if (aggregate is null || (aggregate.Revision.Number != 0 && aggregate.Revision.Number != useCase.Target.Revision))
        {
            return new ValidationResult(ExecuteTargetRequired.Format(typeof(TAggregate), useCase.Target));
        }

        Result<TAggregate> updated = await _root
            .Apply(aggregate, useCase, cancellationToken)
            .ConfigureAwait(false);

        if (!updated.IsSuccessful)
        {
            return updated.Failures;
        }

        return await _store
            .Save(updated.Value, useCase.Target.Identity, cancellationToken)
            .ConfigureAwait(false);
    }
}