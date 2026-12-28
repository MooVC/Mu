namespace Mu.Communications.PubSub.SubscriptionTests;

using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed partial class WhenConstructorIsCalled
{
    private sealed record OpenFact<T>(T Value)
        : Fact<TestData.TestAggregate>;
}