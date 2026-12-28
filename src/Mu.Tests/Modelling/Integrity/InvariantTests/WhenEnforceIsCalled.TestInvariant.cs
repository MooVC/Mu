namespace Mu.Modelling.Integrity.InvariantTests;

using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using Mu.Testing;

public sealed partial class WhenEnforceIsCalled
{
    private sealed class TestInvariant(params ValidationResult[] failures)
        : Invariant<TestData.TestAggregate, TestData.TestMutation>
    {
        public IList<TestData.TestAggregate> Aggregates { get; } = [];

        public IList<TestData.TestMutation> Mutations { get; } = [];

        protected override async IAsyncEnumerable<ValidationResult> PerformEnforce(TestData.TestAggregate aggregate, TestData.TestMutation mutation, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            Aggregates.Add(aggregate);
            Mutations.Add(mutation);

            foreach (ValidationResult failure in failures)
            {
                await Task.CompletedTask;

                yield return failure;
            }
        }
    }
}