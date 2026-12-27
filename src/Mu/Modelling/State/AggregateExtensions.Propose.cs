namespace Mu.Modelling.State;

using Light.GuardClauses;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;
using static Mu.Modelling.State.AggregateExtensions_Resources;

/// <summary>
/// Provides helpers for proposing facts against aggregates.
/// </summary>
public static partial class AggregateExtensions
{
    extension<TAggregate>(TAggregate aggregate)
        where TAggregate : Aggregate
    {
        /// <summary>
        /// Registers a fact proposition and applies matching transforms to derive the next aggregate state.
        /// </summary>
        /// <typeparam name="TFact">The type of fact to propose.</typeparam>
        /// <param name="fact">The fact to add to the pending changes.</param>
        /// <param name="transforms">The transforms to apply to the aggregate in sequence.</param>
        /// <returns>The resulting aggregate with the fact recorded as a pending change.</returns>
        public TAggregate Propose<TFact>(
            TFact fact,
            params IEnumerable<ITransform<TAggregate, TFact>> transforms)
            where TFact : Fact<TAggregate>
        {
            _ = aggregate.MustNotBeNull(message: ProposeAggregateRequired);
            _ = fact.MustNotBeNull(message: ProposeFactRequired);
            _ = transforms.MustNotBeNull(message: ProposeTransformsRequired);

            aggregate = aggregate with
            {
                Propositions = [.. aggregate.Propositions, fact],
            };

            return transforms.ApplyAll(aggregate, fact);
        }
    }
}