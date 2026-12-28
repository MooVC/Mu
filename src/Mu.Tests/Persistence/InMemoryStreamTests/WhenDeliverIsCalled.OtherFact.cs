namespace Mu.Persistence.InMemoryStreamTests;

using Mu.Modelling.Behavior;

public sealed partial class WhenDeliverIsCalled
{
    private sealed record OtherFact : Fact<OtherAggregate>;
}