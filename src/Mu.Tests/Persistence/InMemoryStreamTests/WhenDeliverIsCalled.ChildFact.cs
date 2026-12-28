namespace Mu.Persistence.InMemoryStreamTests;

public sealed partial class WhenDeliverIsCalled
{
    private sealed record ChildFact(int Value) : ParentFact(Value);
}