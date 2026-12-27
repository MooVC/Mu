namespace Mu.Modelling.Services;

using Light.GuardClauses;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using static Mu.Modelling.Services.ITransformExtensions_Resources;

/// <summary>
/// Provides helpers to apply one or more transforms to an aggregate across a sequence of facts.
/// </summary>
public static partial class ITransformExtensions
{
    extension(ITransform transform)
    {
        /// <summary>
        /// Applies one transform over a sequence of facts.
        /// </summary>
        /// <param name="aggregate">The initial aggregate state.</param>
        /// <param name="facts">The facts to apply in sequence.</param>
        /// <returns>The resulting aggregate, or the original aggregate if there are no facts.</returns>
        public Aggregate ApplyAll(Aggregate aggregate, params IEnumerable<Fact> facts)
        {
            _ = transform.MustNotBeNull(message: ApplyAllTransformRequired);

            IEnumerable<ITransform> transforms = [transform];

            return transforms.ApplyAll(aggregate, facts);
        }
    }

    extension(IEnumerable<ITransform> transforms)
    {
        /// <summary>
        /// Applies multiple transforms over a sequence of facts.
        /// </summary>
        /// <param name="aggregate">The initial aggregate state.</param>
        /// <param name="facts">The facts to process in order, applying every transform to each fact.</param>
        /// <returns>The final aggregate state, or the original state if there are no facts or transforms.</returns>
        public Aggregate ApplyAll(Aggregate aggregate, params IEnumerable<Fact> facts)
        {
            _ = transforms.MustNotBeNull(message: ApplyAllTransformsRequired);
            _ = aggregate.MustNotBeNull(message: ApplyAllAggregateRequired);
            _ = facts.MustNotBeNull(message: ApplyAllFactsRequired);

            foreach (Fact fact in facts)
            {
                _ = fact.MustNotBeNull(message: ApplyAllFactRequired);

                foreach (ITransform transform in transforms)
                {
                    aggregate = transform.MustNotBeNull(message: ApplyAllTransformItemRequired).Apply(aggregate, fact);
                }
            }

            return aggregate;
        }
    }

    extension<TAggregate>(ITransform<TAggregate> transform)
        where TAggregate : Aggregate
    {
        /// <summary>
        /// Applies one transform over a sequence of facts.
        /// </summary>
        /// <param name="aggregate">The initial aggregate state.</param>
        /// <param name="facts">The facts to apply in sequence.</param>
        /// <returns>The resulting aggregate, or the original aggregate if there are no facts.</returns>
        public TAggregate ApplyAll(TAggregate aggregate, params IEnumerable<Fact> facts)
        {
            _ = transform.MustNotBeNull(message: ApplyAllTransformRequired);

            IEnumerable<ITransform<TAggregate>> transforms = [transform];

            return transforms.ApplyAll(aggregate, facts);
        }
    }

    extension<TAggregate>(IEnumerable<ITransform<TAggregate>> transforms)
        where TAggregate : Aggregate
    {
        /// <summary>
        /// Applies multiple transforms over a sequence of facts.
        /// </summary>
        /// <param name="aggregate">The initial aggregate state.</param>
        /// <param name="facts">The facts to process in order, applying every transform to each fact.</param>
        /// <returns>The final aggregate state, or the original state if there are no facts or transforms.</returns>
        public TAggregate ApplyAll(TAggregate aggregate, params IEnumerable<Fact> facts)
        {
            _ = transforms.MustNotBeNull(message: ApplyAllTransformsRequired);
            _ = aggregate.MustNotBeNull(message: ApplyAllAggregateRequired);
            _ = facts.MustNotBeNull(message: ApplyAllFactsRequired);

            foreach (Fact fact in facts)
            {
                _ = fact.MustNotBeNull(message: ApplyAllFactRequired);

                foreach (ITransform<TAggregate> transform in transforms)
                {
                    aggregate = transform.MustNotBeNull(message: ApplyAllTransformItemRequired).Apply(aggregate, fact);
                }
            }

            return aggregate;
        }
    }

    extension<TAggregate, TFact>(ITransform<TAggregate, TFact> transform)
        where TAggregate : Aggregate
        where TFact : Fact
    {
        /// <summary>
        /// Applies one transform over a sequence of facts.
        /// </summary>
        /// <param name="aggregate">The initial aggregate state.</param>
        /// <param name="facts">The facts to apply in sequence.</param>
        /// <returns>The resulting aggregate, or the original aggregate if there are no facts.</returns>
        public TAggregate ApplyAll(TAggregate aggregate, params IEnumerable<TFact> facts)
        {
            _ = transform.MustNotBeNull(message: ApplyAllTransformRequired);

            IEnumerable<ITransform<TAggregate, TFact>> transforms = [transform];

            return transforms.ApplyAll(aggregate, facts);
        }
    }

    extension<TAggregate, TFact>(IEnumerable<ITransform<TAggregate, TFact>> transforms)
        where TAggregate : Aggregate
        where TFact : Fact
    {
        /// <summary>
        /// Applies multiple transforms over a sequence of facts.
        /// </summary>
        /// <param name="aggregate">The initial aggregate state.</param>
        /// <param name="facts">The facts to process in order, applying every transform to each fact.</param>
        /// <returns>The final aggregate state, or the original state if there are no facts or transforms.</returns>
        public TAggregate ApplyAll(TAggregate aggregate, params IEnumerable<TFact> facts)
        {
            _ = transforms.MustNotBeNull(message: ApplyAllTransformsRequired);
            _ = aggregate.MustNotBeNull(message: ApplyAllAggregateRequired);
            _ = facts.MustNotBeNull(message: ApplyAllFactsRequired);

            foreach (TFact fact in facts)
            {
                _ = fact.MustNotBeNull(message: ApplyAllFactRequired);

                foreach (ITransform<TAggregate, TFact> transform in transforms)
                {
                    aggregate = transform.MustNotBeNull(message: ApplyAllTransformItemRequired).Apply(aggregate, fact);
                }
            }

            return aggregate;
        }
    }
}