namespace Mu.Modelling.Services;

using Mu.Modelling.Behavior;
using Mu.Modelling.State;

/// <summary>
/// Derives the next state of <typeparamref name="TAggregate"/> from a <typeparamref name="TFact"/>.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type to update.</typeparam>
/// <typeparam name="TFact">The type of fact that changes the state.</typeparam>
public interface ITransform<TAggregate, in TFact>
    where TAggregate : Aggregate
    where TFact : Fact
{
    /// <summary>
    /// Applies a fact to the supplied aggregate.
    /// </summary>
    /// <param name="aggregate">The initial aggregate state.</param>
    /// <param name="fact">The domain fact to apply.</param>
    /// <returns>The aggregate state after the fact has been applied.</returns>
    TAggregate Apply(TAggregate aggregate, TFact fact);
}