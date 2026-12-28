namespace Mu.Persistence.InMemoryStreamTests;

using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed partial class WhenDeliverIsCalled
{
    private record ParentFact(int Value) : Fact<TestData.TestAggregate>;
}