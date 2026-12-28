namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using Mu.Modelling.Behavior;

public sealed partial class WhenConstructorIsCalled
{
    private sealed record OpenFact<T>(T Value) : Fact<Account>;
}