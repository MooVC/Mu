namespace Mu.Modelling.Services;

using System;
using MooVC;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using static Mu.Modelling.Services.Transform_Resources;

/// <summary>
/// Applies a collection of transforms for one concrete fact type.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type to update.</typeparam>
/// <typeparam name="TFact">The type of fact accepted by the transforms.</typeparam>
/// <param name="transforms">The transforms to apply in sequence.</param>
internal sealed class Transform<TAggregate, TFact>(IEnumerable<ITransform<TAggregate, TFact>> transforms)
    : ITransform<TAggregate>
    where TAggregate : Aggregate
    where TFact : Fact
{
    /// <inheritdoc/>
    public TAggregate Apply(TAggregate aggregate, Fact fact)
    {
        if (fact is not TFact expected)
        {
            throw new ArgumentException(ApplyFactTypeRequired.Format(typeof(TFact), fact.GetType()), nameof(fact));
        }

        return transforms.ApplyAll(aggregate, expected);
    }
}