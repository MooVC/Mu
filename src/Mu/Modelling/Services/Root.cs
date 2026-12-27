namespace Mu.Modelling.Services;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Mu.Modelling.Behavior;
using Mu.Modelling.Integrity;
using Mu.Modelling.State;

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
    /// <inheritdoc/>
    public async Task<Result<TAggregate>> Apply(TAggregate aggregate, TMutation mutation, CancellationToken cancellationToken)
    {
        ImmutableArray<ValidationResult> failures = await invariants
            .EnforceAll(aggregate, mutation, cancellationToken)
            .ConfigureAwait(false);

        if (failures.Length == 0)
        {
            return aggregate.Propose(mutation, transforms);
        }

        return failures;
    }
}