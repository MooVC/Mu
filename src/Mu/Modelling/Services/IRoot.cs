namespace Mu.Modelling.Services;

using Mu.Modelling.Behavior;
using Mu.Modelling.State;

/// <summary>
/// Orchestrates the enforcement of the invariants associated with the <typeparamref name="TAggregate"/> for the proposed <typeparamref name="TMutation"/>.
/// If the invariants are upheld, the transforms associated with the mutation will be applied.
/// </summary>
/// <typeparam name="TAggregate">The concrete type of the <see cref="Aggregate"/>.</typeparam>
/// <typeparam name="TMutation">The concrete type of the <see cref="Mutational"/>.</typeparam>
public interface IRoot<TAggregate, in TMutation>
    where TAggregate : Aggregate
    where TMutation : Mutational
{
    /// <summary>
    /// Validates the mutation and applies the resulting fact when all invariants hold.
    /// </summary>
    /// <param name="aggregate">The initial aggregate state.</param>
    /// <param name="mutation">The proposed change to the aggregate.</param>
    /// <param name="cancellationToken">The token used to cancel execution.</param>
    /// <returns>The updated aggregate or the validation failures that prevented the change.</returns>
    Task<Result<TAggregate>> Apply(TAggregate aggregate, TMutation mutation, CancellationToken cancellationToken);
}