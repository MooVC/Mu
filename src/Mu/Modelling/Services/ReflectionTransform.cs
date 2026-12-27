namespace Mu.Modelling.Services;

using System;
using System.Collections;
using System.Collections.Generic;
using Light.GuardClauses;
using MooVC;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using static Mu.Modelling.Services.ReflectionTransform_Resources;

/// <summary>
/// Resolves transforms for the runtime fact type and applies them in registration order.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type to update.</typeparam>
/// <param name="provider">The service provider used to resolve matching transforms.</param>
public sealed class ReflectionTransform<TAggregate>(IServiceProvider provider)
    : ITransform<TAggregate>
    where TAggregate : Aggregate
{
    private static readonly Type _aggregate = typeof(TAggregate);
    private static readonly Type _enumerable = typeof(IEnumerable<>);
    private static readonly Type _transform = typeof(ITransform<,>);
    private static readonly Type _wrapper = typeof(Transform<,>);
    private readonly IServiceProvider _provider = provider.MustNotBeNull(message: ConstructorProviderRequired);

    /// <inheritdoc/>
    public TAggregate Apply(TAggregate aggregate, Fact fact)
    {
        _ = aggregate.MustNotBeNull(message: ApplyAggregateRequired.Format(typeof(TAggregate)));
        _ = fact.MustNotBeNull(message: ApplyFactRequired.Format(typeof(TAggregate)));

        Type type = fact.GetType();
        Type transform = _transform.MakeGenericType(_aggregate, type);
        object? matches = _provider.GetService(_enumerable.MakeGenericType(transform));

        if (matches is not IEnumerable transforms)
        {
            return aggregate;
        }

        Type wrapper = _wrapper.MakeGenericType(_aggregate, type);

        ITransform<TAggregate> instance = (ITransform<TAggregate>?)Activator.CreateInstance(wrapper, [transforms])
            ?? throw new InvalidOperationException(ApplyInstanceRequired.Format(typeof(TAggregate), type));

        return instance.Apply(aggregate, fact);
    }
}