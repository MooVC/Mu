namespace Mu.Modelling.Integrity;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using Light.GuardClauses;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using static Mu.Modelling.Integrity.IInvariantExtensions_Resources;

/// <summary>
/// Provides helpers to enforce collections of invariants.
/// </summary>
public static partial class IInvariantExtensions
{
    extension<TAggregate, TIntent>(IEnumerable<IInvariant<TAggregate, TIntent>> invariants)
        where TAggregate : Aggregate
        where TIntent : Mutational
    {
        /// <summary>
        /// Enforces all provided invariants and returns the collected failures.
        /// </summary>
        /// <param name="aggregate">The aggregate state to validate.</param>
        /// <param name="intent">The proposed change to the aggregate.</param>
        /// <param name="cancellationToken">The token used to cancel validation.</param>
        /// <returns>All validation failures in invariant enumeration order.</returns>
        public async Task<ImmutableArray<ValidationResult>> EnforceAll(
            TAggregate aggregate,
            TIntent intent,
            CancellationToken cancellationToken)
        {
            _ = invariants.MustNotBeNull(message: EnforceAllInvariantsRequired);
            _ = aggregate.MustNotBeNull(message: EnforceAllAggregateRequired);
            _ = intent.MustNotBeNull(message: EnforceAllIntentRequired);

            cancellationToken.ThrowIfCancellationRequested();

            var failures = new List<ValidationResult>();

            foreach (IInvariant<TAggregate, TIntent> invariant in invariants)
            {
                _ = invariant.MustNotBeNull(message: EnforceAllInvariantRequired);

                await foreach (ValidationResult failure in invariant.Enforce(aggregate, intent, cancellationToken))
                {
                    failures.AddRange(failure);
                }
            }

            return [.. failures];
        }
    }
}