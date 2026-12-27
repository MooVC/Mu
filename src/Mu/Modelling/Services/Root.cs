namespace Mu.Modelling.Services;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Light.GuardClauses;
using Mu.Modelling.Behavior;
using Mu.Modelling.Integrity;
using Mu.Modelling.State;
using static Mu.Modelling.Services.Root_Resources;

/// <summary>
/// Checks invariants before converting a mutation to a fact and proposing it on the aggregate.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type to update.</typeparam>
/// <typeparam name="TFact">The type of fact produced by a valid mutation.</typeparam>
/// <typeparam name="TMutation">The type of mutation to validate.</typeparam>
/// <param name="invariants">The rules that must hold for the change to proceed.</param>
/// <param name="transforms">The transforms applied to the aggregate for the proposed fact.</param>
public sealed class Root<TAggregate, TFact, TMutation>(IEnumerable<IInvariant<TAggregate, TMutation>> invariants, IEnumerable<ITransform<TAggregate, TFact>> transforms)
    : IRoot<TAggregate, TMutation>
    where TAggregate : Aggregate
    where TFact : Fact<TAggregate>, IConvertFrom<TFact, TMutation>
    where TMutation : Mutational
{
    private readonly IEnumerable<IInvariant<TAggregate, TMutation>> _invariants = invariants.MustNotBeNull(message: ConstructorInvariantsRequired);
    private readonly IEnumerable<ITransform<TAggregate, TFact>> _transforms = transforms.MustNotBeNull(message: ConstructorTransformsRequired);

    /// <inheritdoc/>
    public async Task<Result<TAggregate>> Apply(TAggregate aggregate, TMutation mutation, CancellationToken cancellationToken)
    {
        _ = aggregate.MustNotBeNull(message: ApplyAggregateRequired);
        _ = mutation.MustNotBeNull(message: ApplyMutationRequired);

        cancellationToken.ThrowIfCancellationRequested();

        ImmutableArray<ValidationResult> failures = await _invariants
            .EnforceAll(aggregate, mutation, cancellationToken)
            .ConfigureAwait(false);

        if (failures.Length == 0)
        {
            return aggregate.Propose(mutation, _transforms);
        }

        return failures;
    }
}