namespace Mu.Communications.Messaging.EventTests;

using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed partial class WhenFromFactIsCalled
{
    private sealed record PrivateFact : Fact<TestData.TestAggregate>;
}