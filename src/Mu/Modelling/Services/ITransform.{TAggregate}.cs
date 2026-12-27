namespace Mu.Modelling.Services;

using Mu.Modelling.Behavior;
using Mu.Modelling.State;

/// <summary>
/// Derives the next state of <typeparamref name="TAggregate"/> from a domain fact.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type to update.</typeparam>
public interface ITransform<TAggregate>
    where TAggregate : Aggregate
{
    /// <summary>
    /// Applies a fact to the supplied aggregate.
    /// </summary>
    /// <param name="aggregate">The initial aggregate state.</param>
    /// <param name="fact">The domain fact to apply.</param>
    /// <returns>The aggregate state after the fact has been applied.</returns>
    TAggregate Apply(TAggregate aggregate, Fact fact);
}