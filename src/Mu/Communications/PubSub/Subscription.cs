namespace Mu.Communications.PubSub;

using Light.GuardClauses;
using Mu.Modelling.Behavior;
using static Mu.Communications.PubSub.Subscription_Resources;

/// <summary>
/// Identifies a consumer of one fact type or all facts of one aggregate and controls its retry behavior.
/// </summary>
public sealed class Subscription
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Subscription"/> class.
    /// </summary>
    /// <param name="name">The stable consumer name, shared across restarts and replicas.</param>
    /// <param name="fact">The concrete fact type or the closed aggregate <c>Fact&lt;TAggregate&gt;</c> base.</param>
    /// <param name="maxAttempts">The maximum number of attempts, including the first.</param>
    /// <param name="retryDelay">The delay between attempts. Defaults to one second.</param>
    public Subscription(string name, Type fact, int maxAttempts = 3, TimeSpan? retryDelay = default)
    {
        Name = name.MustNotBeNullOrWhiteSpace(message: ConstructorNameRequired);
        Fact = fact.MustNotBeNull(message: ConstructorFactRequired);
        MaxAttempts = maxAttempts.MustBePositive(message: ConstructorMaxAttemptsRequired);
        RetryDelay = retryDelay ?? TimeSpan.FromSeconds(1);

        bool aggregate = fact.IsGenericType && fact.GetGenericTypeDefinition() == typeof(Fact<>);

        if (!typeof(Fact).IsAssignableFrom(fact) || fact.ContainsGenericParameters || (fact.IsAbstract && !aggregate))
        {
            throw new ArgumentException(ConstructorFactInvalid, nameof(fact));
        }

        if (RetryDelay < TimeSpan.Zero || RetryDelay > TimeSpan.FromMilliseconds(int.MaxValue))
        {
            throw new ArgumentOutOfRangeException(nameof(retryDelay), ConstructorRetryDelayInvalid);
        }
    }

    /// <summary>Gets the exact fact type or the aggregate fact base to deliver.</summary>
    /// <value>A concrete fact type for an exact match, or <c>Fact&lt;TAggregate&gt;</c> for all facts of one aggregate.</value>
    public Type Fact { get; }

    /// <summary>Gets the maximum number of attempts before dead lettering.</summary>
    /// <value>The number of attempts allowed per event, including the first delivery.</value>
    public int MaxAttempts { get; }

    /// <summary>Gets the stable consumer name.</summary>
    /// <value>The consumer name that identifies delivery progress for this fact filter across restarts.</value>
    public string Name { get; }

    /// <summary>Gets the minimum delay between failed attempts.</summary>
    /// <value>The time after a failure before the event becomes eligible for another attempt.</value>
    public TimeSpan RetryDelay { get; }
}