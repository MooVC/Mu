namespace Mu.Modelling.Services;

using Mu.Modelling.Behavior;
using Mu.Modelling.State;

/// <summary>
/// Derives the next state of an aggregate from a domain fact.
/// </summary>
public interface ITransform
{
    /// <summary>
    /// Applies a fact to the supplied aggregate.
    /// </summary>
    /// <param name="aggregate">The initial aggregate state.</param>
    /// <param name="fact">The domain fact to apply.</param>
    /// <returns>The aggregate state after the fact has been applied.</returns>
    Aggregate Apply(Aggregate aggregate, Fact fact);
}