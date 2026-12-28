namespace Mu.Communications.PubSub.ReflectionPolicyDirectoryTests;

using Mu.Communications.Messaging;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Testing;

public sealed partial class WhenFindIsCalled
{
    private sealed record NonGenericEvent
        : Event
    {
        public override DateTimeOffset CommittedAt => TestData.CommittedAt;

        public override Fact Fact => new TestData.TestFact();

        public override Ledger Ledger => TestData.CreateLedger();

        public override DateTimeOffset PreparedAt => TestData.PreparedAt;

        internal override Revision Revision => TestData.CreateRevision();
    }
}