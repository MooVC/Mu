namespace Mu.Modelling.Integrity;

using System.ComponentModel.DataAnnotations;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;

/// <summary>
/// Defines asynchronous invariant checks for mutational use cases.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type to validate.</typeparam>
/// <typeparam name="TIntent">The mutational use case type.</typeparam>
public interface IInvariant<in TAggregate, in TIntent>
    where TAggregate : Aggregate
    where TIntent : Mutational
{
    /// <summary>
    /// Enforces invariant rules for a mutation against an aggregate.
    /// </summary>
    /// <param name="aggregate">The aggregate state to validate.</param>
    /// <param name="mutation">The proposed change to the aggregate.</param>
    /// <param name="cancellationToken">The token used to cancel validation.</param>
    /// <returns>A sequence of validation failures, empty when the mutation satisfies the invariant.</returns>
    IAsyncEnumerable<ValidationResult> Enforce(TAggregate aggregate, TIntent mutation, CancellationToken cancellationToken);
}