namespace Mu.Persistence.RequestFingerprintTests;

using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed partial class WhenCreateIsCalled
{
    private sealed record Request(Dictionary<string, int[]> Items)
        : Creational<TestData.TestAggregate>;
}